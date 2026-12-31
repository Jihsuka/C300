-- Point 4: knowledge base with publishing, search, ticket linking and suggestions.
CREATE TABLE IF NOT EXISTS KnowledgeArticle (
    Pid              INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TITLE            VARCHAR(200) NOT NULL,
    BODY             TEXT        NOT NULL,
    CATEGORY         VARCHAR(80)  NOT NULL,
    ISPUBLISHED      BOOLEAN      NOT NULL DEFAULT FALSE,
    CREATEDBYID      VARCHAR(8)   NOT NULL REFERENCES ITuser(UserId),
    CREATEDAT        TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    UPDATEDAT        TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS TicketKnowledgeLink (
    Pid              INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TICKETID         INT NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    ARTICLEID        INT NOT NULL REFERENCES KnowledgeArticle(Pid) ON DELETE CASCADE,
    CREATEDBYID      VARCHAR(8) NOT NULL REFERENCES ITuser(UserId),
    CREATEDAT        TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT UQ_TicketKnowledgeLink UNIQUE (TicketId, ArticleId)
);

CREATE INDEX IF NOT EXISTS IX_KnowledgeArticle_Published ON KnowledgeArticle (IsPublished, CreatedAt DESC);
CREATE INDEX IF NOT EXISTS IX_KnowledgeArticle_Search ON KnowledgeArticle (Category, IsPublished);
CREATE INDEX IF NOT EXISTS IX_TicketKnowledgeLink_Ticket ON TicketKnowledgeLink (TicketId);
CREATE INDEX IF NOT EXISTS IX_TicketKnowledgeLink_Article ON TicketKnowledgeLink (ArticleId);

INSERT INTO KnowledgeArticle (Title, Body, Category, IsPublished, CreatedById, CreatedAt, UpdatedAt)
SELECT 'WiFi certificate expired for remote staff',
       'Remote users cannot connect after certificate renewal. Clear the cached certificate, reconnect to the corporate VPN, and confirm the certificate chain is trusted. If the error persists, reset the adapter and verify the date/time on the device.',
       'Network', TRUE, '21019209', NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM KnowledgeArticle WHERE Title = 'WiFi certificate expired for remote staff');

INSERT INTO KnowledgeArticle (Title, Body, Category, IsPublished, CreatedById, CreatedAt, UpdatedAt)
SELECT 'Reset a forgotten account password',
       'Use the self-service password portal or contact the service desk. Have your student/employee ID and a recovery method ready. After resetting, sign out and sign back in to refresh existing sessions.',
       'AccountAccess', TRUE, '21019209', NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM KnowledgeArticle WHERE Title = 'Reset a forgotten account password');

INSERT INTO KnowledgeArticle (Title, Body, Category, IsPublished, CreatedById, CreatedAt, UpdatedAt)
SELECT 'Printer offline on the 3rd floor',
       'Confirm the printer is powered and the network cable is connected. Clear the print queue, restart the Print Spooler service, and reinstall the printer if the queue remains stuck. Check the 3rd-floor printer page for the current device status.',
       'Hardware', TRUE, '21019209', NOW(), NOW()
WHERE NOT EXISTS (SELECT 1 FROM KnowledgeArticle WHERE Title = 'Printer offline on the 3rd floor');