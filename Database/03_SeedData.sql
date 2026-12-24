-- ============================================================
-- JAY MATAJI GROUPS - SEED DATA
-- ============================================================
USE JayMatajiGroupsCRM;
GO

-- Admin (password: Admin@123 - SHA256 hash)
-- To generate hash: Use the app's login page or run sp helper
INSERT INTO Admin (Username, PasswordHash, FullName, Email, Mobile)
VALUES ('admin', 'e86f78a8a3caf0b60d8e74e5942aa6d86dc150cd3c03338aef25b7d2d7e3acc7', 
        'Jay Mataji Admin', 'admin@jaymataji.com', '9999999999');
-- Note: Password = Admin@123
-- Hash is SHA256("Admin@123") = e86f78a8a3caf0b60d8e74e5942aa6d86dc150cd3c03338aef25b7d2d7e3acc7

-- Sample Brokers
INSERT INTO Brokers (Name, AgencyName, Mobile, WhatsApp, Email, AreaCovered, BrokerType, CommissionType, CommissionValue, Status)
VALUES 
('Ramesh Patel', 'Patel Properties', '9876543210', '9876543210', 'ramesh@patel.com', 'Satellite, Bopal', 'Individual', 'Percentage', 0.5, 'Active'),
('Suresh Shah', 'Shah Realty', '9876543211', '9876543211', 'suresh@shah.com', 'Prahlad Nagar, Anandnagar', 'Agency', 'Percentage', 0.75, 'Active'),
('Mahesh Kumar', NULL, '9876543212', '9876543212', NULL, 'Vastrapur, Thaltej', 'Individual', 'Percentage', 0.5, 'Active');

-- Sample Customers
INSERT INTO Customers (FullName, Mobile, WhatsApp, Email, CustomerType, PreferredLocation, BudgetMin, BudgetMax, PropertyType, BHK, Furnishing, LeadSource, Status, IsDirectCustomer)
VALUES
('Amit Sharma', '9988776655', '9988776655', 'amit@email.com', 'Buyer', 'Satellite', 4500000, 7000000, 'Flat', '2 BHK', 'Semi-Furnished', 'Website', 'Hot', 1),
('Priya Mehta', '9977665544', '9977665544', 'priya@email.com', 'Buyer', 'Bopal', 3000000, 5000000, 'Flat', '3 BHK', 'Furnished', 'Referral', 'Active', 1),
('Rajan Desai', '9966554433', '9966554433', 'rajan@email.com', 'Seller', 'Prahlad Nagar', NULL, NULL, 'Row House', NULL, NULL, 'Walk-in', 'Active', 1);

-- Sample Properties
INSERT INTO Properties (OwnerName, OwnerMobile, Location, Address, PropertyType, BHK, CarpetArea, BuiltUpArea, ExpectedPrice, Facing, Floor, Furnishing, Availability, IsDirectOwner, Description)
VALUES
('Vijay Patel', '9811223344', 'Satellite', 'B-204, Shivalik Apartments, Satellite Rd, Ahmedabad', 'Flat', '2 BHK', 950, 1150, 6500000, 'East', '2nd', 'Semi-Furnished', 'Available', 1, '2 BHK flat in prime Satellite location. Well maintained, vastu compliant.'),
('Hetal Shah', '9822334455', 'Bopal', 'A-102, Nirvana Heights, Bopal, Ahmedabad', 'Flat', '3 BHK', 1350, 1600, 4800000, 'North', '1st', 'Furnished', 'Available', 1, 'Spacious 3 BHK fully furnished. Near DP Road. Ready to move.'),
('Sunil Joshi', '9833445566', 'Prahlad Nagar', '12, Gulmohar Society, Prahlad Nagar, Ahmedabad', 'Row House', '4 BHK', 2200, 2600, 12000000, 'West', 'Ground', 'Unfurnished', 'Available', 1, '4 BHK row house. Corner plot. Excellent location near corporate road.');

-- Sample Requirements
INSERT INTO CustomerRequirements (CustomerId, Location, PropertyType, BudgetMin, BudgetMax, AreaMin, AreaMax, BHK, Furnishing)
VALUES
(1, 'Satellite', 'Flat', 4500000, 7000000, 850, 1200, '2 BHK', 'Semi-Furnished'),
(2, 'Bopal', 'Flat', 3000000, 5500000, 1200, 1700, '3 BHK', 'Furnished');

-- Sample Follow-ups
INSERT INTO FollowUps (CustomerId, FollowUpDate, CallNotes, Status)
VALUES
(1, CAST(GETDATE() AS DATE), 'Customer interested in Satellite properties. Called and confirmed budget.', 'Pending'),
(2, CAST(DATEADD(DAY,1,GETDATE()) AS DATE), 'Site visit scheduled for tomorrow.', 'Pending');

PRINT 'Sample data inserted successfully.';
GO
