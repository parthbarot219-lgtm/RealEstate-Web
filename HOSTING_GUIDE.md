# JAY MATAJI GROUPS CRM — COMPLETE HOSTING GUIDE

---

## PROJECT DETAILS

| Item | Detail |
|---|---|
| Application | ASP.NET Core MVC (.NET 9) |
| Database | Microsoft SQL Server |
| Media Storage | ImageKit CDN (cloud) |
| Auth | Cookie-based, single admin |
| Project Folder | JayMatajiGroups_Starter/JayMatajiGroups |

---

## STEP 1 — PUBLISH THE APP

Run this on your development machine:

```bash
cd "d:\Learnig Projects\JayMatajiGroups_Starter\JayMatajiGroups"
dotnet publish -c Release -o ./publish
```

This creates a `publish/` folder. Copy its entire contents to your server.

---

## STEP 2 — DATABASE SETUP

Connect to your hosted SQL Server in SSMS and run these scripts **in order**:

| # | File | Purpose |
|---|---|---|
| 1 | Database/01_CreateDatabase.sql | Create all tables |
| 2 | Database/02_StoredProcedures.sql | Create all stored procedures |
| 3 | Database/03_SeedData.sql | Admin user + sample data |
| 4 | Database/04_AddPropertyPurpose.sql | PropertyPurpose columns |
| 5 | Database/05_ImageKitColumns.sql | ImageKit URL columns |

---

## STEP 3 — UPDATE appsettings.json

Replace the connection string with your hosted SQL Server details.
Remove `Integrated Security=True` and use SQL login instead:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=YOUR_SERVER_IP;Database=JayMatajiGroupsCRM;User Id=YOUR_SQL_USER;Password=YOUR_SQL_PASSWORD;Encrypt=True;TrustServerCertificate=True;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ImageKit": {
    "PublicKey": "public_NxE8FTn6nqTukL4E37cqhatsBnI=",
    "UrlEndpoint": "https://ik.imagekit.io/jo8ywiftc",
    "MaxFileSizeMB": 10,
    "AllowedImageTypes": "jpg,jpeg,png,webp",
    "AllowedVideoTypes": "mp4,mov,avi"
  },
  "AllowedHosts": "*"
}
```

---

## STEP 4 — SET IMAGEKIT PRIVATE KEY (ENVIRONMENT VARIABLE)

The private key must NEVER go in appsettings.json.
Set it as an environment variable on your server.

**On IIS (web.config):**
```xml
<aspNetCore processPath="dotnet" arguments=".\JayMatajiGroups.dll" stdoutLogEnabled="false">
  <environmentVariables>
    <environmentVariable name="ASPNETCORE_ENVIRONMENT" value="Production" />
    <environmentVariable name="IMAGEKIT__PrivateKey" value="private_o02p4eytLUNZBFFr5WvwA3wD4yU=" />
  </environmentVariables>
</aspNetCore>
```

**On Azure App Service (Application Settings):**
```
Name:  IMAGEKIT__PrivateKey
Value: private_o02p4eytLUNZBFFr5WvwA3wD4yU=
```

**On Linux systemd service:**
```ini
Environment=IMAGEKIT__PrivateKey=private_o02p4eytLUNZBFFr5WvwA3wD4yU=
```

---

---

**Step-by-step:**

```bash
# 1. Install .NET 9 Runtime
sudo apt-get update
sudo apt-get install -y dotnet-aspnetcore-runtime-9.0

# 2. Install SQL Server on Linux (or skip and use a remote SQL Server)
# https://docs.microsoft.com/en-us/sql/linux/quickstart-install-connect-ubuntu

# 3. Copy publish/ folder to server
scp -r ./publish user@your-server-ip:/var/www/jaymataji

# 4. Set folder permissions
sudo chown -R www-data:www-data /var/www/jaymataji

# 5. Create systemd service
sudo nano /etc/systemd/system/jaymataji.service
```

Paste this into the service file:

```ini
[Unit]
Description=Jay Mataji Groups CRM
After=network.target

[Service]
WorkingDirectory=/var/www/jaymataji
ExecStart=/usr/bin/dotnet /var/www/jaymataji/JayMatajiGroups.dll
Restart=always
RestartSec=10
SyslogIdentifier=jaymataji
User=www-data
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=ASPNETCORE_URLS=http://localhost:5000
Environment=IMAGEKIT__PrivateKey=private_o02p4eytLUNZBFFr5WvwA3wD4yU=

[Install]
WantedBy=multi-user.target
```

```bash
# 6. Start the service
sudo systemctl daemon-reload
sudo systemctl enable jaymataji
sudo systemctl start jaymataji
sudo systemctl status jaymataji

# 7. Install Nginx
sudo apt-get install -y nginx

# 8. Configure Nginx reverse proxy
sudo nano /etc/nginx/sites-available/jaymataji
```

Paste this Nginx config:

```nginx
server {
    listen 80;
    server_name yourdomain.com www.yourdomain.com;

    location / {
        proxy_pass         http://localhost:5000;
        proxy_http_version 1.1;
        proxy_set_header   Upgrade $http_upgrade;
        proxy_set_header   Connection keep-alive;
        proxy_set_header   Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header   X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header   X-Forwarded-Proto $scheme;
    }
}
```

```bash
# 9. Enable the site
sudo ln -s /etc/nginx/sites-available/jaymataji /etc/nginx/sites-enabled/
sudo nginx -t
sudo systemctl restart nginx

# 10. Install SSL with Certbot (free)
sudo apt-get install -y certbot python3-certbot-nginx
sudo certbot --nginx -d yourdomain.com -d www.yourdomain.com
```

---

## SSL CERTIFICATE

| Hosting | How to get SSL |
|---|---|
| Azure | Automatic (free on *.azurewebsites.net) |
| IIS (Windows VPS) | Win-ACME: https://www.win-acme.com |
| Linux + Nginx | Certbot: sudo certbot --nginx |
| Shared hosting | Usually provided by host control panel |

---

## FIREWALL / PORTS

| Port | Open to |
|---|---|
| 80 | Public (HTTP, redirects to HTTPS) |
| 443 | Public (HTTPS) |
| 1433 | App server only — never expose SQL Server port publicly |

---

## SERVER MINIMUM REQUIREMENTS

| Item | Minimum |
|---|---|
| .NET Runtime | ASP.NET Core 9.0 |
| RAM | 2 GB (4 GB recommended) |
| Disk | 5 GB |
| OS | Windows Server 2016+ or Ubuntu 20.04+ |
| SQL Server | SQL Server 2019+ or Azure SQL or SQL Server Express |

---

## PRE-LAUNCH CHECKLIST

- [ ] dotnet publish -c Release completed
- [ ] All 5 SQL scripts executed on hosted database
- [ ] appsettings.json connection string updated (SQL login, no Integrated Security)
- [ ] IMAGEKIT__PrivateKey set as environment variable (not in appsettings.json)
- [ ] Admin password changed in database
- [ ] ASPNETCORE_ENVIRONMENT set to Production
- [ ] SSL certificate configured
- [ ] Application starts and login page loads at your domain
- [ ] Admin login works with new password
- [ ] Property listing page loads
- [ ] Public enquiry forms load at /CustomerEnquiry and /PropertyEnquiry
- [ ] ImageKit photo upload works on a test property

---

## IMAGEKIT ACCOUNT DETAILS

| Item | Value |
|---|---|
| URL Endpoint | https://ik.imagekit.io/jo8ywiftc |
| Public Key | public_NxE8FTn6nqTukL4E37cqhatsBnI= |
| Private Key | Set via environment variable only |
| Dashboard | https://imagekit.io/dashboard |

---

## NUGET PACKAGES IN PROJECT

| Package | Version | Purpose |
|---|---|---|
| Dapper | 2.1.100 | Database ORM |
| Microsoft.Data.SqlClient | 6.1.3 | SQL Server driver |
| ClosedXML | 0.105.1 | Excel export |
| iTextSharp.LGPLv2.Core | 3.8.9 | PDF generation |
| Imagekit | 6.8.0 | ImageKit CDN uploads |

---

## QUICK REFERENCE URLS AFTER HOSTING

| URL | Page |
|---|---|
| /Account/Login | Admin login |
| /Dashboard | Main dashboard |
| /Customer | Customer management |
| /Property | Property inventory |
| /Matching | Smart property matching |
| /Broker | Broker management |
| /Deal | Deals and brokerage |
| /Report | Reports |
| /CustomerEnquiry | Public customer enquiry form (no login) |
| /PropertyEnquiry | Public property listing form (no login) |

---

*Jay Mataji Groups CRM — ASP.NET Core 9 / SQL Server / ImageKit*
