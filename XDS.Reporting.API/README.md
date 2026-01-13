## 🏗️ Architecture

XDS.Reporting.API/
├── Application/ # API Controllers
│  └─| DTOs/ # Entity Models
│  └─├ Interfaces/ # Interface
│  └─├ Models/ # Entity Models
│  └─├ Services/ # Models
├── Controllers/ # API Controllers
├── Infrastructure/Data
├── Properties/ # Build properties
├── Shared/ # Pagination
├── appsettings.json # Configuration
├── Program.cs # Application startup
└── XDS.Reporting.API.sln



## 🏗️ Architecture
## 🔐 Security
## 🚀 Features
## ⚙️ Tech Stack


# 🏗️ Billing Management Portal

## 📌 Overview

Billing Portal is a **professional internal web application** designed to manage Billing, roles, authentication, and activity tracking within an organization.
The project follows **Clean Architecture principles**, ensuring scalability, maintainability, and testability.

---

## 🚀 Tech Stack

* **Backend**: ASP.NET Core Web API
* **Language**: C#
* **Database**: SQL Server
* **ORM**: Dapper
* **Authentication**: JWT (JSON Web Token)
* **Logging**: Built-in .NET Logging
* **API Documentation**: Swagger / OpenAPI

---

## 🏗️ Project Architecture

```
EmployeeMgmtPortal/
├── Controllers/                 # API Controllers (HTTP endpoints)
├── Data/                        # DbContext, Migrations, Database Config
├── DTOs/                        # Data Transfer Objects
├── Models/
│   └── Entities/                # Domain / Entity Models
├── Services/                    # Business Logic Layer
├── Repositories/                # Data Access Layer
├── Properties/                  # Build & launch settings
├── appsettings.json             # Application configuration
├── Program.cs                   # Application startup & middleware
└── EmployeeMgmtPortal.csproj    # Project file
```

---

## 🧩 Architecture Principles

* **Separation of Concerns**
  Each layer has a single responsibility

* **Clean Code**
  Readable, maintainable, and testable code

* **Dependency Injection**
  Used across services and repositories

* **DTO Pattern**
  Prevents exposing entities directly

---

## 🔐 Security

* JWT-based authentication
* Role-based authorization (Admin, User, etc.)
* Passwords stored securely (non hashed)
* Login activity tracking (IP, User-Agent)

---

## 📊 Key Features

* User Management (Create, Update, Activate/Deactivate)
* Role & Department Management
* Authentication & Authorization
* Login & Logout History Tracking
* API Pagination & Filtering
* Centralized Logging

---

## 🧪 API Documentation

Swagger is enabled by default.

```
https://localhost:{port}/swagger
```

---

## ⚙️ Configuration

Update database connection in:

```
appsettings.json
```

Example:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=XdsGhanabase;Trusted_Connection=True;"
}
```

---

## 📦 Database

* Dapper
* SQL Server 2012
* Strong relational integrity
* Views on Sql server to acelerate the method GET

---

## 👨‍💻 Author

**Moise Diarra**
Senior Software Developer

---

## 📄 License

This project is proprietary and intended for internal use.
