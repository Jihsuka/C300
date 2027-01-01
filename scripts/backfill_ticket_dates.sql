-- One-time demo backfill for ticket history reporting.
-- Run manually after the C300 database exists. It replaces only rows titled "Backfill %".
-- The goal is to make Monthly (30 days), Quarterly (90 days), Yearly (365 days)
-- and Default/all-time chart data visibly different.

DELETE FROM ticket WHERE title LIKE 'Backfill %';

INSERT INTO ticket
 (title, description, category, priority, status, submittedbyid, submittedat, impact, urgency, location, lastupdatedat)
VALUES
('Backfill 2025-03 network outage','Older network incident used to make the all-time/default chart differ.','Network','High','Closed','21019209','2025-03-12 10:00:00+08','High','Medium','Lab 1.02','2025-03-12 10:00:00+08'),
('Backfill 2025-05 laptop repair','Older hardware repair used for historical reporting.','Hardware','Medium','Resolved','21019206','2025-05-20 14:30:00+08','Medium','Low','Lab 2.01','2025-05-20 14:30:00+08'),
('Backfill 2025-08 account access','Older account-access request.','Account','Low','Open','22019137','2025-08-14 09:15:00+08','Low','Low','Library 3.04','2025-08-14 09:15:00+08'),
('Backfill 2026-01 desktop failure','Early-2026 hardware incident.','Hardware','High','Closed','21019209','2026-01-15 11:00:00+08','High','High','Lab 2.04','2026-01-15 11:00:00+08'),
('Backfill 2026-02 wifi drop','Early-2026 network ticket.','Network','Medium','Pending','21019206','2026-02-10 08:45:00+08','Medium','Medium','Room 1.01','2026-02-10 08:45:00+08'),
('Backfill 2026-03 LMS access','Early-2026 software access ticket.','Software','Low','Resolved','21041616','2026-03-22 13:20:00+08','Low','Low','Office 3.11','2026-03-22 13:20:00+08'),
('Backfill 2026-04 portal login','Early-2026 account-access ticket.','Account','Medium','Open','22019137','2026-04-05 16:10:00+08','Medium','Medium','Library 3.04','2026-04-05 16:10:00+08'),
('Backfill 2026-05 desktop outage','Mid-2026 hardware incident.','Hardware','High','Closed','21019209','2026-05-18 10:05:00+08','High','High','Lab 2.04','2026-05-18 10:05:00+08'),
('Backfill 2026-06 wifi slow','Mid-2026 network ticket.','Network','Low','Pending','21019206','2026-06-22 15:40:00+08','Low','Medium','Room 1.01','2026-06-22 15:40:00+08'),
('Backfill 2026-07 software install','Mid-2026 software request.','Software','Medium','Resolved','21041616','2026-07-14 11:30:00+08','Medium','Low','Office 3.11','2026-07-14 11:30:00+08'),
('Backfill 2026-08 other request','Mid-2026 other service request.','Other','High','Open','22019137','2026-08-08 09:50:00+08','High','Medium','Lab 1.02','2026-08-08 09:50:00+08'),
('Backfill 2026-09 account reset','Late-2026 account-access ticket.','Account','Low','Closed','21019209','2026-09-30 14:15:00+08','Low','Low','Library 3.04','2026-09-30 14:15:00+08'),
('Backfill 2026-10 desktop repair','Late-2026 hardware ticket for the quarterly view.','Hardware','Medium','Pending','21019206','2026-10-12 10:25:00+08','Medium','Medium','Lab 2.01','2026-10-12 10:25:00+08'),
('Backfill 2026-11 wifi outage','Late-2026 network ticket for the quarterly view.','Network','High','Resolved','21041616','2026-11-25 12:00:00+08','High','High','Room 1.01','2026-11-25 12:00:00+08');