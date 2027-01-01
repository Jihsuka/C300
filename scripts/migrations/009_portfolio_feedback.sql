-- Portfolio/iteration 9: service catalog seed, secure ticket status links, CSAT resolved flag.
ALTER TABLE ticket ADD COLUMN IF NOT EXISTS sharetoken VARCHAR(64) NULL;
CREATE UNIQUE INDEX IF NOT EXISTS IX_Ticket_ShareToken ON ticket (sharetoken) WHERE sharetoken IS NOT NULL;

ALTER TABLE csatsurvey ADD COLUMN IF NOT EXISTS wasresolved BOOLEAN NULL;

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Campus wifi and network', 'Wi-Fi, wired network, VPN and campus connectivity issues.', 'Network'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Campus wifi and network');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Laptop and device support', 'Hardware triage, repair, replacement and device loan/return.', 'Hardware'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Laptop and device support');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Software, LMS and course access', 'Installation, licences, LMS/course access and software errors.', 'Software'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Software, LMS and course access');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Classroom AV, projector and room equipment', 'Projectors, displays, audio, room controls and classroom equipment.', 'ServiceRequest'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Classroom AV, projector and room equipment');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Account and portal access', 'Password resets, account unlocks and student/staff portal access.', 'AccountAccess'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Account and portal access');

INSERT INTO ServiceCatalog (Name, Description, Category)
SELECT 'Exam and assessment support', 'Exam setup, assessment tools, room requirements and timetable issues.', 'ServiceRequest'
WHERE NOT EXISTS (SELECT 1 FROM ServiceCatalog WHERE Name = 'Exam and assessment support');