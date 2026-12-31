-- 001_sla_engine.sql
-- Adds policy-driven SLA definitions, a business calendar, and per-ticket SLA snapshots.
-- Safe to re-run: objects are created only when missing and policies are seeded once.

CREATE TABLE IF NOT EXISTS sla_policy (
    pid                             INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    priority                        VARCHAR(10)  NOT NULL,
    category                        VARCHAR(20)  NULL,
    response_minutes                INTEGER      NOT NULL,
    resolution_minutes              INTEGER      NOT NULL,
    escalate_after_response_minutes INTEGER      NULL,
    is_active                       BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at                      TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_SlaPolicy_Priority_Category
    ON sla_policy (priority, category);

CREATE TABLE IF NOT EXISTS business_calendar (
    calendar_date DATE PRIMARY KEY,
    is_closed     BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS ticket_sla (
    pid                INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    ticket_id          INTEGER      NOT NULL UNIQUE REFERENCES ticket(pid) ON DELETE CASCADE,
    policy_pid         INTEGER      NOT NULL REFERENCES sla_policy(pid),
    response_due_at    TIMESTAMPTZ  NOT NULL,
    resolution_due_at  TIMESTAMPTZ  NOT NULL,
    first_response_at  TIMESTAMPTZ  NULL,
    resolved_at        TIMESTAMPTZ  NULL,
    closed_at          TIMESTAMPTZ  NULL,
    state              VARCHAR(20)  NOT NULL DEFAULT 'OnTrack',
    escalated_at       TIMESTAMPTZ  NULL,
    created_at         TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at         TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_TicketSla_State
    ON ticket_sla (state, response_due_at)
    WHERE state NOT IN ('Completed', 'Closed');

-- Default response/resolution targets. Category-specific rows override the
-- priority default when present. Times are business minutes, not wall-clock minutes.
INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'Critical', NULL, 60, 240, 45
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'Critical' AND category IS NULL
);

INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'High', NULL, 240, 480, 180
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'High' AND category IS NULL
);

INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'Medium', NULL, 480, 960, 360
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'Medium' AND category IS NULL
);

INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'Low', NULL, 1440, 2880, 720
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'Low' AND category IS NULL
);

-- A few category-specific defaults. Add/remove rows as the service catalog evolves.
INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'High', 'Hardware', 240, 480, 180
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'High' AND category = 'Hardware'
);

INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'High', 'Network', 120, 360, 60
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'High' AND category = 'Network'
);

INSERT INTO sla_policy (priority, category, response_minutes, resolution_minutes, escalate_after_response_minutes)
SELECT 'High', 'Account', 60, 240, 30
WHERE NOT EXISTS (
    SELECT 1 FROM sla_policy WHERE priority = 'High' AND category = 'Account'
);

-- The calendar is additive: absence means an open business day. Seeding holidays
-- here is optional; leave this empty so existing tickets keep the default schedule.
INSERT INTO business_calendar (calendar_date, is_closed)
SELECT DATE '2027-01-01', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM business_calendar WHERE calendar_date = DATE '2027-01-01'
);

-- Backfill SLA snapshots for tickets that already exist. New tickets get
-- business-hours-aware timestamps; this one-time backfill uses wall-clock
-- intervals so historical rows exist and can be recalculated/flagged.
INSERT INTO ticket_sla
    (ticket_id, policy_pid, response_due_at, resolution_due_at,
     first_response_at, resolved_at, closed_at, state, escalated_at, created_at, updated_at)
SELECT t.pid,
       p.pid,
       t.submittedat + (p.response_minutes * INTERVAL '1 minute'),
       t.submittedat + (p.resolution_minutes * INTERVAL '1 minute'),
       NULL,
       CASE WHEN t.resolvedat IS NOT NULL THEN t.resolvedat END,
       CASE WHEN t.closedat IS NOT NULL THEN t.closedat END,
       CASE WHEN t.resolvedat IS NOT NULL OR t.closedat IS NOT NULL THEN 'Completed' ELSE 'OnTrack' END,
       NULL,
       NOW(),
       NOW()
FROM Ticket t
LEFT JOIN LATERAL (
    SELECT sp.pid, sp.response_minutes, sp.resolution_minutes
    FROM sla_policy sp
    WHERE sp.is_active
      AND sp.priority = t.priority
      AND (sp.category = t.category OR sp.category IS NULL)
    ORDER BY CASE WHEN sp.category = t.category THEN 0 ELSE 1 END, sp.pid
    LIMIT 1
) p ON TRUE
WHERE p.pid IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM ticket_sla s WHERE s.ticket_id = t.pid);
