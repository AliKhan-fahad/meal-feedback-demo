# Feedback and Compliance Demo

An original ASP.NET Core API showing a simple feedback lifecycle and date-filtered dashboard. It uses fictional entries stored in memory.

## Run

Requires .NET 9 SDK. Run dotnet run from this folder.

## API

| Method | Route | Purpose |
| --- | --- | --- |
| GET | /health | Health check |
| GET | /api/feedback | List feedback |
| POST | /api/feedback | Submit feedback |
| PATCH | /api/feedback/{id}/status | Move through New, InReview, and Resolved |
| GET | /api/dashboard?from=...&to=... | Filter and summarize feedback |

Example submit request: {"category":"Service","summary":"Example feedback for a fictional service."}.

## Scope

This independent portfolio sample is written from scratch. It contains no employer code, complaint records, production policy, or operational data.
