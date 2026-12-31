-- Point 9: ITIL/enterprise groundwork: ticket types, service catalog, assets, problems, changes, maintenance, automation, and API.
CREATE TABLE IF NOT EXISTS TicketType (
    Pid        INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Name       VARCHAR(80) NOT NULL UNIQUE,
    IsActive   BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt  TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ServiceCatalog (
    Pid          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Name         VARCHAR(120) NOT NULL,
    Description  TEXT NULL,
    Category     VARCHAR(80) NULL,
    IsActive     BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS Asset (
    Pid           INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    AssetTag      VARCHAR(60) NOT NULL UNIQUE,
    Name          VARCHAR(120) NOT NULL,
    Type          VARCHAR(80) NULL,
    Status        VARCHAR(40) NOT NULL DEFAULT 'In use',
    Location      VARCHAR(120) NULL,
    SerialNumber  VARCHAR(120) NULL,
    CreatedAt     TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS Problem (
    Pid          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Title        VARCHAR(200) NOT NULL,
    Description  TEXT NULL,
    Status       VARCHAR(40) NOT NULL DEFAULT 'Open',
    Severity     VARCHAR(40) NOT NULL DEFAULT 'Medium',
    CreatedAt    TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS ChangeRequest (
    Pid             INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Title           VARCHAR(200) NOT NULL,
    Description     TEXT NULL,
    Status          VARCHAR(40) NOT NULL DEFAULT 'Draft',
    Risk            VARCHAR(40) NOT NULL DEFAULT 'Medium',
    PlannedStart    TIMESTAMPTZ NULL,
    PlannedEnd      TIMESTAMPTZ NULL,
    CreatedAt       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS MaintenanceWindow (
    Pid          INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Title        VARCHAR(160) NOT NULL,
    Start        TIMESTAMPTZ NOT NULL,
    EndTime      TIMESTAMPTZ NOT NULL,
    Description  TEXT NULL,
    IsActive     BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE IF NOT EXISTS AutomationRule (
    Pid         INT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Name        VARCHAR(120) NOT NULL,
    Trigger     VARCHAR(80) NOT NULL,
    Action      VARCHAR(200) NOT NULL,
    IsActive    BOOLEAN NOT NULL DEFAULT TRUE,
    CreatedAt   TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

INSERT INTO TicketType (Name)
SELECT 'Incident' WHERE NOT EXISTS (SELECT 1 FROM TicketType WHERE Name = 'Incident');

INSERT INTO TicketType (Name)
SELECT 'ServiceRequest' WHERE NOT EXISTS (SELECT 1 FROM TicketType WHERE Name = 'ServiceRequest');

INSERT INTO TicketType (Name)
SELECT 'Problem' WHERE NOT EXISTS (SELECT 1 FROM TicketType WHERE Name = 'Problem');

INSERT INTO TicketType (Name)
SELECT 'Change' WHERE NOT EXISTS (SELECT 1 FROM TicketType WHERE Name = 'Change');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Laptop and desktop support', 'Hardware triage, repair and replacement.', 'Hardware'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Laptop and desktop support');

INSERT INTO Asset (AssetTag, Name, Type, Status, Location, SerialNumber)
SELECT 'AST-001', 'Helpdesk workstation 1', 'Workstation', 'In use', 'Helpdesk', 'SN-001'
WHERE NOT EXISTS (SELECT 1 FROM Asset WHERE AssetTag = 'AST-001');

INSERT INTO Problem (Title, Description, Status, Severity)
SELECT 'Intermittent Wi-Fi drops in the lab', 'Several users report brief disconnections during peak hours.', 'Open', 'Medium'
WHERE NOT EXISTS (SELECT 1 FROM Problem WHERE Title = 'Intermittent Wi-Fi drops in the lab');

INSERT INTO ChangeRequest (Title, Description, Status, Risk, PlannedStart, PlannedEnd)
SELECT 'Replace core switch', 'Scheduled firmware upgrade and replacement.', 'Draft', 'High',
       NOW() + INTERVAL '7 days', NOW() + INTERVAL '7 days 4 hours'
WHERE NOT EXISTS (SELECT 1 FROM ChangeRequest WHERE Title = 'Replace core switch');

INSERT INTO MaintenanceWindow (Title, Start, EndTime, Description)
SELECT 'Weekend network maintenance', NOW() + INTERVAL '3 days', NOW() + INTERVAL '3 days 4 hours', 'Core switch and Wi-Fi controller work.'
WHERE NOT EXISTS (SELECT 1 FROM MaintenanceWindow WHERE Title = 'Weekend network maintenance');

INSERT INTO AutomationRule (Name, Trigger, Action)
SELECT 'Route network incidents to the network team', 'TicketCreated', 'Assign to network helpdesk'
WHERE NOT EXISTS (SELECT 1 FROM AutomationRule WHERE Name = 'Route network incidents to the network team');