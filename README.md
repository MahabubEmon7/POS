# POS

Enterprise Point of Sale (POS) software built with **Angular**, **ASP.NET Core (.NET 10)**, **SQL Server**, and **Redis** using Clean Architecture, Repository Pattern, and Unit of Work.

## Stack
- **Backend:** C# / ASP.NET Core 10 (`POS.Domain`, `POS.Application`, `POS.Infrastructure`, `POS.API`)
- **Database:** SQL Server (EF Core + Optimistic Concurrency)
- **Cache & Session:** Redis (`StackExchange.Redis`)
- **Frontend:** Angular (Standalone Components, Signals)
- **Containerization:** Docker & Docker Compose (`nginx` reverse proxy)

## Quick Start (Docker)
```powershell
docker compose up --build -d
```
- Web App: `http://localhost:4200`
- API Health: `http://localhost:4200/api/health`
- Default Admin: `admin@pos.local` / `Admin@123` (PIN: `1234`)
