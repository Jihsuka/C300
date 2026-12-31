-- 002_views_routing.sql
-- Adds per-user saved ticket views and category/load routing rules.
-- Safe to re-run: objects are created only when missing and rules are seeded once.

CREATE TABLE IF NOT EXISTS saved_view (
    pid            INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    userid         VARCHAR(8)  NOT NULL REFERENCES ituser(userid) ON DELETE CASCADE,
    name           VARCHAR(80) NOT NULL,
    status         VARCHAR(16) NULL,
    priority       VARCHAR(10) NULL,
    category       VARCHAR(20) NULL,
    assignedto     VARCHAR(8)  NULL,
    search         TEXT        NULL,
    created_at     TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (userid, name)
);

CREATE INDEX IF NOT EXISTS IX_SavedView_User
    ON saved_view (userid, name);

CREATE TABLE IF NOT EXISTS routing_rule (
    pid           INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    category      VARCHAR(20) NOT NULL,
    priority      VARCHAR(10) NULL,
    helpdeskid    VARCHAR(8)  NOT NULL REFERENCES ituser(userid),
    is_active     BOOLEAN     NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_RoutingRule_Category
    ON routing_rule (category, priority)
    WHERE is_active;

-- Seed one preferred helpdesk per support category. If the preferred agent is
-- unavailable or on leave, assignment falls back to least-loaded load balancing.
INSERT INTO routing_rule (category, priority, helpdeskid, is_active)
SELECT 'Hardware', NULL, '21019206', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM routing_rule
    WHERE category = 'Hardware' AND priority IS NULL AND helpdeskid = '21019206'
);

INSERT INTO routing_rule (category, priority, helpdeskid, is_active)
SELECT 'Software', NULL, '21041616', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM routing_rule
    WHERE category = 'Software' AND priority IS NULL AND helpdeskid = '21041616'
);

INSERT INTO routing_rule (category, priority, helpdeskid, is_active)
SELECT 'Network', NULL, '21019206', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM routing_rule
    WHERE category = 'Network' AND priority IS NULL AND helpdeskid = '21019206'
);

INSERT INTO routing_rule (category, priority, helpdeskid, is_active)
SELECT 'ServiceRequest', NULL, '21041616', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM routing_rule
    WHERE category = 'ServiceRequest' AND priority IS NULL AND helpdeskid = '21041616'
);

INSERT INTO routing_rule (category, priority, helpdeskid, is_active)
SELECT 'AccountAccess', NULL, '21041616', TRUE
WHERE NOT EXISTS (
    SELECT 1 FROM routing_rule
    WHERE category = 'AccountAccess' AND priority IS NULL AND helpdeskid = '21041616'
);