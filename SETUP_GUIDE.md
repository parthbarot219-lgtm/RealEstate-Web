# Jay Mataji Groups CRM – Setup Guide

## Step 1: SQL Server Setup

1. Open **SQL Server Management Studio (SSMS)**
2. Connect to your SQL Server (default: `.` or `localhost`)
3. Run the scripts **in order**:
   - `Database/01_CreateDatabase.sql` – Creates database and all tables
   - `Database/02_StoredProcedures.sql` – Creates all stored procedures
   - `Database/03_SeedData.sql` – Inserts admin + sample data
4. Apply `Database/RUN_ALL_MIGRATIONS.sql`, then `Database/07_AddNewPropertyFields.sql` and `Database/08_PriceTextFields.sql` in that order. Migration 08 adds the budget/price text columns used by customer, requirement, enquiry, and property saves.

## Step 2: Configure Connection String

Edit `appsettings.json`:
```json
"DefaultConnection": "Server=.;Database=JayMatajiGroupsCRM;Trusted_Connection=True;TrustServerCertificate=True;"
```

Change `Server=.` to your SQL Server instance name if different.

## Step 3: Run the Application

```bash
cd "d:\Learnig Projects\JayMatajiGroups_Starter\JayMatajiGroups"
dotnet run
```

Then open: **https://localhost:5001** (or the port shown in terminal)

## Step 4: Login

- **Username:** `admin`
- **Password:** `Admin@123`

---

## URL Reference

| URL | Description |
|-----|-------------|
| `/` | Dashboard (requires login) |
| `/Customer` | Customer management |
| `/Property` | Property inventory |
| `/Matching` | Smart property matching |
| `/Broker` | Broker management |
| `/Deal` | Deals and brokerage |
| `/FollowUp` | Follow-up management |
| `/EnquiryAdmin/CustomerEnquiries` | Admin: view customer enquiries |
| `/EnquiryAdmin/PropertyEnquiries` | Admin: view property submissions |
| `/Report` | All reports + Excel export |
| **`/CustomerEnquiry`** | **PUBLIC: Customer enquiry form** |
| **`/PropertyEnquiry`** | **PUBLIC: Property listing form** |

---

## WhatsApp Integration

All WhatsApp buttons use the **Click-to-Chat** method:
```
https://wa.me/91{number}?text={pre-filled message}
```
- No API key needed
- No cost
- Works on mobile and desktop
- Pre-filled messages include property details automatically

---

## Smart Property Matching

Matching runs entirely in C# (no AI API calls):

| Criterion | Weight |
|-----------|--------|
| Location | 30% |
| Property Type | 20% |
| Budget | 20% |
| BHK | 15% |
| Area | 10% |
| Furnishing | 5% |

**100% match** = location + type + budget + BHK + area + furnishing all match.

---

## Broker Chain Example

**Customer Side:** Customer → Broker A → Broker B → Jay Mataji Groups  
**Property Side:** Owner → Broker C → Jay Mataji Groups

When creating a deal:
1. Create the deal (customer + property + amount)
2. Go to Brokerage page
3. Add broker commissions for each side
4. Company commission = Total Brokerage – All Broker Commissions

---

## Project Structure

```
JayMatajiGroups/
├── Controllers/         MVC controllers
├── Models/              All entity models  
├── Repositories/        Dapper data access
├── Services/            Matching & brokerage calculator
├── Data/                DbContext (connection factory)
├── Views/               Razor views
│   ├── Dashboard/
│   ├── Customer/
│   ├── Property/
│   ├── Broker/
│   ├── Matching/
│   ├── Deal/
│   ├── FollowUp/
│   ├── EnquiryAdmin/
│   ├── CustomerEnquiry/  (PUBLIC – no login)
│   ├── PropertyEnquiry/  (PUBLIC – no login)
│   └── Report/
├── Database/            SQL scripts
│   ├── 01_CreateDatabase.sql
│   ├── 02_StoredProcedures.sql
│   └── 03_SeedData.sql
└── wwwroot/
    ├── css/crm.css      Premium CRM styles
    └── uploads/         Property photos
```

---

## To Change Admin Password

Run in SSMS:
```sql
USE JayMatajiGroupsCRM;
-- SHA256 of your new password (lowercase hex)
UPDATE Admin SET PasswordHash = '<sha256_hash>' WHERE Username = 'admin';
```

Or generate hash using any online SHA256 tool and paste it.

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| Cannot connect to DB | Check SQL Server is running; verify Server name in appsettings.json |
| Login fails | Run 03_SeedData.sql; password is `Admin@123` |
| Photos not uploading | Ensure `wwwroot/uploads/properties/` folder exists and app has write permission |
| Port conflict | Change port in `Properties/launchSettings.json` |
