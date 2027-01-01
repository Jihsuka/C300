-- 010: knowledge article expiry, ownership metadata, feedback and search logs
ALTER TABLE KnowledgeArticle
    ADD COLUMN IF NOT EXISTS EXPIRESON TIMESTAMP NULL;

UPDATE KnowledgeArticle
SET EXPIRESON = UPDATEDAT + INTERVAL '2 years'
WHERE EXPIRESON IS NULL;

CREATE TABLE IF NOT EXISTS KnowledgeSearchLog (
    Id SERIAL PRIMARY KEY,
    Query VARCHAR(200) NOT NULL,
    ResultCount INT NOT NULL DEFAULT 0,
    SearchedAt TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_KnowledgeSearchLog_SearchedAt ON KnowledgeSearchLog (SearchedAt DESC);
CREATE INDEX IF NOT EXISTS IX_KnowledgeSearchLog_Query ON KnowledgeSearchLog (Query);

CREATE TABLE IF NOT EXISTS KnowledgeFeedback (
    Id SERIAL PRIMARY KEY,
    ArticleId INT NOT NULL REFERENCES KnowledgeArticle (Pid) ON DELETE CASCADE,
    TicketId INT NULL,
    Rating INT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment TEXT NULL,
    CreatedAt TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS IX_KnowledgeFeedback_Article ON KnowledgeFeedback (ArticleId);