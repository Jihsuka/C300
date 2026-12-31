-- C300 PostgreSQL schema + seed (local/test use; drops existing C300 tables)
DROP TABLE IF EXISTS UserNotification CASCADE;
DROP TABLE IF EXISTS PasswordResetToken CASCADE;
DROP TABLE IF EXISTS Notification CASCADE;
DROP TABLE IF EXISTS TicketHistory CASCADE;
DROP TABLE IF EXISTS TicketAttachment CASCADE;
DROP TABLE IF EXISTS TicketComment CASCADE;
DROP TABLE IF EXISTS TicketLink CASCADE;
DROP TABLE IF EXISTS Ticket CASCADE;
DROP TABLE IF EXISTS Leave CASCADE;
DROP TABLE IF EXISTS FAQ CASCADE;
DROP TABLE IF EXISTS Adhoc CASCADE;
DROP TABLE IF EXISTS ITuser CASCADE;

CREATE TABLE ITuser (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    UserId                VARCHAR(8)    NOT NULL UNIQUE,
    UserPw                VARCHAR(255)  NOT NULL,              -- BCrypt hash
    Email                 VARCHAR(80)   NOT NULL UNIQUE,
    MobileNo              VARCHAR(8)    NOT NULL,
    NationalId            VARCHAR(10)   NOT NULL DEFAULT '',
    UserRole              VARCHAR(10)   NOT NULL,
    School                VARCHAR(5)    NOT NULL,
    LastLogin             TIMESTAMPTZ   NULL,
    IsAvailable           BOOLEAN       NOT NULL DEFAULT TRUE,
    MustChangePassword    BOOLEAN       NOT NULL DEFAULT FALSE,
    IsAccountLocked       BOOLEAN       NOT NULL DEFAULT FALSE
);

CREATE TABLE Ticket (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Title                 VARCHAR(80)   NOT NULL,
    Description           TEXT          NULL,
    CATEGORY              VARCHAR(20)   NOT NULL,
    PRIORITY              VARCHAR(10)   NOT NULL,
    STATUS                VARCHAR(16)   NOT NULL,
    SUBMITTEDBYID         VARCHAR(8)    NOT NULL REFERENCES ITuser(UserId),
    SUBMITTEDAT           TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    ASSIGNEDTO            VARCHAR(8)    NULL REFERENCES ITuser(UserId),
    SOLUTION              TEXT          NULL,
    RESOLVEDAT            TIMESTAMPTZ   NULL,
    CLOSEDAT              TIMESTAMPTZ   NULL,
    IMPACT                VARCHAR(10)   NOT NULL DEFAULT 'Medium',
    URGENCY               VARCHAR(10)   NOT NULL DEFAULT 'Medium',
    LOCATION              VARCHAR(200)  NULL,
    ASSETTAG              VARCHAR(80)   NULL,
    CIID                  VARCHAR(80)   NULL,
    DUPLICATEOF           INT           NULL REFERENCES Ticket(Pid),
    CUSTOMFIELDS          TEXT          NULL,
    LASTUPDATEDAT         TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_Ticket_Status ON Ticket (STATUS);
CREATE INDEX IX_Ticket_Submitted ON Ticket (SUBMITTEDBYID);
CREATE INDEX IX_Ticket_Assigned ON Ticket (ASSIGNEDTO);
CREATE INDEX IX_Ticket_Priority_Status ON Ticket (PRIORITY, STATUS);

CREATE TABLE TicketComment (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TicketId              INT           NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    AuthorId              VARCHAR(8)    NOT NULL,
    AuthorName            VARCHAR(40)   NOT NULL,
    AuthorRole            VARCHAR(10)   NOT NULL,
    Body                  TEXT          NOT NULL,
    PostedAt              TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    IsInternal            BOOLEAN       NOT NULL DEFAULT FALSE
);

CREATE INDEX IX_TicketComment_Ticket ON TicketComment (TicketId, PostedAt);

CREATE TABLE TicketAttachment (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TicketId              INT           NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    FileName              VARCHAR(255)  NOT NULL,
    StoredFileName        VARCHAR(255)  NOT NULL UNIQUE,
    ContentType           VARCHAR(80)   NOT NULL,
    SizeBytes             BIGINT        NOT NULL,
    UploadedById          VARCHAR(8)    NOT NULL,
    UploadedAt            TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_TicketAttachment_Ticket ON TicketAttachment (TicketId);

CREATE TABLE TicketHistory (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TicketId              INT           NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    ChangedById           VARCHAR(8)    NOT NULL,
    FromStatus            VARCHAR(32)   NULL,
    ToStatus              VARCHAR(32)   NOT NULL,
    Notes                 VARCHAR(500)  NULL,
    Solution              TEXT          NULL,
    ChangedAt             TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_TicketHistory_Ticket ON TicketHistory (TicketId, ChangedAt DESC);

CREATE TABLE TicketLink (
    Pid                INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    TicketId           INT NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    RelatedTicketId    INT NOT NULL REFERENCES Ticket(Pid) ON DELETE CASCADE,
    LinkType           VARCHAR(20) NOT NULL,
    CreatedById        VARCHAR(8) NOT NULL REFERENCES ITuser(UserId),
    CreatedAt          TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT UQ_TicketLink UNIQUE (TicketId, RelatedTicketId, LinkType),
    CONSTRAINT CK_TicketLink_Self CHECK (TicketId <> RelatedTicketId)
);
CREATE INDEX IX_TicketLink_Ticket ON TicketLink (TicketId, CreatedAt DESC);
CREATE INDEX IX_Ticket_DuplicateOf ON Ticket (DUPLICATEOF);

CREATE TABLE Leave (
    LeaveID               INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    SubmittedById         VARCHAR(8)    NOT NULL REFERENCES ITuser(UserId),
    LeaveStartDate        TIMESTAMPTZ   NOT NULL,
    LeaveEndDate          TIMESTAMPTZ   NOT NULL,
    Reason                VARCHAR(200)  NOT NULL,
    Status                VARCHAR(16)   NOT NULL DEFAULT 'Pending',
    ReviewedById          VARCHAR(8)    NULL REFERENCES ITuser(UserId),
    ReviewNotes           VARCHAR(200)  NULL,
    SubmittedAt           TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    ReviewedAt            TIMESTAMPTZ   NULL
);

CREATE INDEX IX_Leave_Submitted ON Leave (SubmittedById);
CREATE INDEX IX_Leave_Status_Dates ON Leave (Status, LeaveStartDate, LeaveEndDate);

CREATE TABLE FAQ (
    FaqID                 INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    FaqTitle              VARCHAR(80)   NOT NULL,
    FaqDescription        VARCHAR(150)  NOT NULL DEFAULT '',
    FaqAnswer             VARCHAR(500)  NOT NULL
);

CREATE TABLE Adhoc (
    ID                    INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Title                 VARCHAR(200)  NOT NULL,
    NotifDate             DATE          NOT NULL,
    NotifDesc             VARCHAR(1000) NOT NULL
);

CREATE TABLE PasswordResetToken (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Email                 VARCHAR(80)   NOT NULL,
    TokenHash             VARCHAR(255)  NOT NULL,
    ExpiresAt             TIMESTAMPTZ   NOT NULL,
    IsUsed                BOOLEAN       NOT NULL DEFAULT FALSE,
    CreatedAt             TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    UsedByIp              VARCHAR(45)   NULL
);

CREATE INDEX IX_PasswordResetToken_Email ON PasswordResetToken (Email, CreatedAt DESC);

CREATE TABLE Notification (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Type                  VARCHAR(20)   NOT NULL DEFAULT 'System',
    Title                 VARCHAR(120)  NOT NULL,
    Body                  TEXT          NOT NULL,
    RelatedTicketId       INT           NULL REFERENCES Ticket(Pid) ON DELETE SET NULL,
    PinPriority           INT           NOT NULL DEFAULT 0,
    StartsAt              TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    ExpiresAt             TIMESTAMPTZ   NULL,
    IsActive              BOOLEAN       NOT NULL DEFAULT TRUE,
    CreatedById           VARCHAR(8)    NULL REFERENCES ITuser(UserId),
    CreatedAt             TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_Notification_Active ON Notification (IsActive, StartsAt DESC);

CREATE TABLE UserNotification (
    Pid                   INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    NotificationId        INT           NOT NULL REFERENCES Notification(Pid) ON DELETE CASCADE,
    UserId                VARCHAR(8)    NOT NULL REFERENCES ITuser(UserId),
    Status                VARCHAR(16)   NOT NULL DEFAULT 'Unread',
    ReadAt                TIMESTAMPTZ   NULL,
    DeliveredAt           TIMESTAMPTZ   NOT NULL DEFAULT NOW()
);

CREATE INDEX IX_UserNotification_User ON UserNotification (UserId, Status);

-- Test accounts: passwords are the ones documented in the README.
INSERT INTO ITuser (UserId, UserPw, Email, MobileNo, NationalId, UserRole, School, LastLogin, IsAvailable, MustChangePassword, IsAccountLocked) VALUES
('22019137', '$2a$12$QvlkjnUugQ1OrfJPPReK/.7zuVW2SDrH76Deo5gyicHbAu.R5zVDu', '22019137@myrp.edu.sg', '90018788', 'S1234567A', 'user', 'SAS', NOW() - INTERVAL '1 day', TRUE, FALSE, FALSE),
('21019209', '$2a$12$7seRpV2NOml18QuFgUWDJuHP.5Yp1ODDPOpFv0tBUZA9R4WOOoc8S', '21019209@myrp.edu.sg', '83058770', 'S2345678B', 'admin', 'SOI', NOW() - INTERVAL '1 day', TRUE, FALSE, FALSE),
('21041616', '$2a$12$ijC/hHiqGf/RinzWgHtDs.q2HqPr0g8xhgBsLVev5fhtxQaGrcA8q', '21041616@myrp.edu.sg', '97264701', 'S3456789C', 'helpdesk', 'STA', NOW() - INTERVAL '1 day', TRUE, FALSE, FALSE),
('21019206', '$2a$12$J7vByn5tAK5iALrWx.pblejU/t95944of6/vKJELDi305/ixYhIJe', '21019206@myrp.edu.sg', '84716618', 'S4567890D', 'helpdesk', 'SMC', NOW() - INTERVAL '1 day', TRUE, FALSE, FALSE);

INSERT INTO Ticket (Title, Description, CATEGORY, PRIORITY, STATUS, SUBMITTEDBYID, SUBMITTEDAT, ASSIGNEDTO, SOLUTION, RESOLVEDAT, CLOSEDAT, LASTUPDATEDAT) VALUES
('Laptop will not boot', 'Student reports a black screen and repeating power-on cycle.', 'Hardware', 'Critical', 'Open', '22019137', NOW() - INTERVAL '6 hours', '21041616', NULL, NULL, NULL, NOW() - INTERVAL '30 minutes'),
('WiFi keeps disconnecting', 'Connection drops every few minutes on the second floor.', 'Network', 'High', 'Pending', '22019137', NOW() - INTERVAL '2 days', '21019206', NULL, NULL, NULL, NOW() - INTERVAL '1 day'),
('Cannot access school email', 'Outlook shows a sign-in loop since this morning.', 'Account', 'Medium', 'Resolved', '22019137', NOW() - INTERVAL '1 day', '21041616', 'Password reset completed; mailbox repointed to the new profile.', NOW() - INTERVAL '2 hours', NULL, NOW() - INTERVAL '2 hours'),
('Printer offline on 3rd floor', 'The shared printer shows offline but the queue is empty.', 'Hardware', 'Low', 'Closed', '22019137', NOW() - INTERVAL '2 days', '21019206', 'Restarted print server and cleared the stuck print job.', NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day', NOW() - INTERVAL '1 day'),
('New account setup', 'New student needs an account and first-login guidance.', 'Account', 'Medium', 'Submitted', '22019137', NOW() - INTERVAL '20 minutes', NULL, NULL, NULL, NULL, NOW() - INTERVAL '20 minutes');

INSERT INTO TicketComment (TicketId, AuthorId, AuthorName, AuthorRole, Body, PostedAt, IsInternal) VALUES
(1, '22019137', 'Student', 'user', 'The screen stays black even after a hard reset.', NOW() - INTERVAL '5 hours', FALSE),
(1, '21041616', 'Helpdesk', 'helpdesk', 'Internal: checking the power supply and BIOS logs before dispatch.', NOW() - INTERVAL '4 hours', TRUE),
(3, '22019137', 'Student', 'user', 'The email works now. Thanks!', NOW() - INTERVAL '1 hour', FALSE);

INSERT INTO TicketHistory (TicketId, ChangedById, FromStatus, ToStatus, Notes, Solution, ChangedAt) VALUES
(1, '21041616', 'Submitted', 'Open', 'Assigned to helpdesk and started triage.', NULL, NOW() - INTERVAL '5 hours'),
(3, '21041616', 'Open', 'Resolved', 'Password reset and mailbox verification.', 'Password reset completed; mailbox repointed to the new profile.', NOW() - INTERVAL '2 hours'),
(4, '21019206', 'Resolved', 'Closed', 'Print server restarted; queue cleared.', 'Restarted print server and cleared the stuck print job.', NOW() - INTERVAL '1 day');

INSERT INTO Leave (SubmittedById, LeaveStartDate, LeaveEndDate, Reason, Status, ReviewedById, ReviewNotes, SubmittedAt, ReviewedAt) VALUES
('21041616', NOW() - INTERVAL '3 days', NOW() + INTERVAL '2 days', 'Approved leave', 'Approved', '21019209', 'Coverage arranged.', NOW() - INTERVAL '5 days', NOW() - INTERVAL '5 days'),
('21019206', NOW() + INTERVAL '5 days', NOW() + INTERVAL '9 days', 'Annual leave request', 'Pending', NULL, NULL, NOW() - INTERVAL '1 day', NULL),
('21019209', NOW() - INTERVAL '10 days', NOW() - INTERVAL '10 days', 'Admin leave', 'Approved', '21019209', 'Reviewed.', NOW() - INTERVAL '12 days', NOW() - INTERVAL '12 days');

INSERT INTO FAQ (FaqTitle, FaqDescription, FaqAnswer) VALUES
('Account creation', 'How do I create an account?', 'Use the Register page and follow the email verification steps.'),
('Ticket progression', 'How can I track my ticket?', 'Open My Tickets and view the status and latest comment.'),
('Creating a ticket', 'How do I log a ticket?', 'Click New Ticket, fill in the title, description, category and priority, then submit.'),
('Attachments', 'Can I attach files to a ticket?', 'Yes. Use the attachment option on the ticket form; allowed file types and size limits apply.');

INSERT INTO Adhoc (Title, NotifDate, NotifDesc) VALUES
('Server down', CURRENT_DATE, 'Server maintenance and wifi interruption'),
('Ticket system slow', CURRENT_DATE, 'High load during peak hours');

INSERT INTO Notification (Type, Title, Body, RelatedTicketId, PinPriority, StartsAt, ExpiresAt, IsActive, CreatedById, CreatedAt) VALUES
('System', 'Scheduled maintenance', 'The helpdesk portal will be unavailable for 15 minutes tonight.', NULL, 5, NOW() - INTERVAL '1 hour', NOW() + INTERVAL '7 days', TRUE, NULL, NOW() - INTERVAL '1 hour'),
('Ticket', 'Ticket assigned to you', 'A new ticket has been assigned to your queue.', 1, 0, NOW() - INTERVAL '30 minutes', NULL, TRUE, '21041616', NOW() - INTERVAL '30 minutes');

INSERT INTO UserNotification (NotificationId, UserId, Status, ReadAt, DeliveredAt) VALUES
(1, '22019137', 'Read', NOW() - INTERVAL '1 hour', NOW() - INTERVAL '1 hour'),
(2, '21041616', 'Unread', NULL, NOW() - INTERVAL '30 minutes'),
(2, '22019137', 'Unread', NULL, NOW() - INTERVAL '30 minutes');