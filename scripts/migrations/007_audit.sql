-- Point 7: audit logging and operational reporting.
CREATE TABLE IF NOT EXISTS AuditEvent (
    Pid         INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    EntityType  VARCHAR(50)  NOT NULL,
    EntityId    INT          NOT NULL,
    Action      VARCHAR(80)  NOT NULL,
    UserId      VARCHAR(50)  NULL,
    Details     TEXT         NULL,
    CreatedAt   TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_AuditEvent_CreatedAt ON AuditEvent (CreatedAt DESC);
CREATE INDEX IF NOT EXISTS IX_AuditEvent_Entity ON AuditEvent (EntityType, EntityId);