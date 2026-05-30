# Admin Backend System

## Overview

Admin Backend System is a backend application designed for managing e-commerce administrative operations, business workflows, integrations, and pricing management.

The system provides APIs and backend services for administration, data management, authentication, and business process automation.

---

## Features

* Administrative backend management
* REST API development
* Authentication & authorization
* Business workflow handling
* Database integration and data operations
* Pricing and product management logic
* Email service configuration
* JWT authentication
* Stripe payment configuration support
* Enterprise system integration support

---

## Technology Stack

* **Backend:** ASP.NET Core / C#
* **Architecture:** Layered Architecture (DAL / Logic / Web API)
* **Database:** SQL Server
* **Authentication:** JWT
* **Payments:** Stripe Integration
* **Email Services:** SMTP Configuration
* **Version Control:** Git / GitHub

---

## Project Structure

```text
COMCOWEBSHOP/
DAL/
LOGIC/
```

* **COMCOWEBSHOP** → Main API project
* **DAL** → Data Access Layer
* **LOGIC** → Business Logic Layer

---

## Setup Instructions

### Clone Repository

```bash
git clone https://github.com/Sanjanajose/admin-backend-system.git
```

### Run Application

1. Open solution file in Visual Studio / VS Code.
2. Restore dependencies.
3. Configure environment variables or local configuration.
4. Build and run the application.

---

## Security Note

Sensitive configuration values such as:

* Database credentials
* API keys
* Mail passwords
* Payment secrets

should be managed using **environment variables** or secure configuration methods and should not be committed to source control.

---
