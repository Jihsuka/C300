-- Point 6: post-resolution CSAT surveys and reporting.
CREATE TABLE IF NOT EXISTS CsatSurvey (
    Pid          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TicketId     INT NOT NULL UNIQUE REFERENCES ticket(pid),
    Token        VARCHAR(64) NOT NULL UNIQUE,
    Score        INT NULL CHECK (Score BETWEEN 1 AND 5),
    Comment      TEXT NULL,
    SubmittedAt  TIMESTAMPTZ NULL,
    CreatedAt    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    SentAt       TIMESTAMPTZ NULL
);

CREATE INDEX IF NOT EXISTS IX_CsatSurvey_SubmittedAt ON CsatSurvey (SubmittedAt);