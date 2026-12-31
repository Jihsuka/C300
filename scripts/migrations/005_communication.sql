-- Point 5: email templates, inbound mail-to-ticket, reply headers and attachments.
ALTER TABLE TicketComment
    ADD COLUMN IF NOT EXISTS MessageId VARCHAR(320) NULL,
    ADD COLUMN IF NOT EXISTS InReplyTo VARCHAR(320) NULL;

CREATE TABLE IF NOT EXISTS EmailTemplate (
    Pid          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Code         VARCHAR(50)  NOT NULL UNIQUE,
    Subject      VARCHAR(200) NOT NULL,
    Body         TEXT         NOT NULL,
    IsPublished  BOOLEAN      NOT NULL DEFAULT TRUE,
    CreatedAt    TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    UpdatedAt    TIMESTAMPTZ  NOT NULL DEFAULT NOW()
);

INSERT INTO EmailTemplate (Code, Subject, Body)
SELECT 'acknowledged', '[Ticket #{0}] We have received your request',
       'Hello,

Thank you for contacting the IT Helpdesk. Ticket #{0} ({1}) has been received and is with the service desk.

Please do not send duplicate requests. You can reply to this email to add information.'

WHERE NOT EXISTS (SELECT 1 FROM EmailTemplate WHERE Code = 'acknowledged');

INSERT INTO EmailTemplate (Code, Subject, Body)
SELECT 'resolved', '[Ticket #{0}] Your request has been resolved',
       'Hello,

Ticket #{0} ({1}) has been resolved.

Resolution: {2}

If you are still experiencing the issue, reply to this email and we will reopen the ticket.'

WHERE NOT EXISTS (SELECT 1 FROM EmailTemplate WHERE Code = 'resolved');

INSERT INTO EmailTemplate (Code, Subject, Body)
SELECT 'waiting', '[Ticket #{0}] We need more information',
       'Hello,

To continue working on ticket #{0} ({1}), please provide the following information in your reply:

{2}

Thank you.'

WHERE NOT EXISTS (SELECT 1 FROM EmailTemplate WHERE Code = 'waiting');