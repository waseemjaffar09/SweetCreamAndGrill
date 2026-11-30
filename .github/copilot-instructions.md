# GitHub Copilot Instructions — Sweet Cream & Grill

These instructions apply to all AI-assisted development in this repository.

## Project Summary

Sweet Cream & Grill is an independent restaurant online ordering system (customer website + admin portal), inspired by https://order.toasttab.com/online/sweets-town-1108-high-road. Frontend and backend live in the same solution (`sweetcreamandgrill.slnx`) and Git repository.

## Required Reading

Read the relevant documentation before implementing any functionality:

- [README.md](../README.md) — setup, build and run instructions.
- [docs/REQUIREMENTS.md](../docs/REQUIREMENTS.md) — planned functional and non-functional requirements.
- [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) — architecture style, layer responsibilities, dependency rules.
- [docs/DATABASE.md](../docs/DATABASE.md) — conceptual database design and data rules.
- [docs/API-STANDARDS.md](../docs/API-STANDARDS.md) — REST, routing, error, security and idempotency standards.
- [docs/CODING-STANDARDS.md](../docs/CODING-STANDARDS.md) — C#, Angular and testing standards.
- [docs/IMPLEMENTATION.md](../docs/IMPLEMENTATION.md) — roadmap, implementation progress and development history.

## Technology Baseline

- .NET 10 (LTS), C#, ASP.NET Core Web API (controllers), xUnit.
- Angular 22, standalone components, strict TypeScript, SCSS.
- Do not change framework versions without explicit approval.

## Architecture Rules

- Follow Clean Architecture principles and maintain a modular monolith.
- Follow the established project dependency rules:
  - Domain: no project references, no framework or infrastructure dependencies.
  - Application: references Domain only.
  - Infrastructure: references Application and Domain.
  - API: references Application and Infrastructure.
  - UnitTests: references Domain and Application.
  - IntegrationTests: references API.
  - Angular Client: communicates with the backend only through HTTP APIs (and SignalR when introduced).
- Keep API controllers lightweight; never implement business rules in controllers.
- Validate all business-critical operations on the backend (prices, totals, availability, discounts, delivery rules, order status transitions). Never trust client-calculated values.
- Do not introduce microservices, Kafka, RabbitMQ, Redis, Kubernetes, event sourcing, full CQRS infrastructure, MediatR, or generic repository abstractions unless explicitly requested.

## Coding Rules

- Inspect existing code before creating or modifying files.
- Reuse existing components and services wherever appropriate; avoid duplicate implementations.
- Avoid unnecessary abstractions and overengineering.
- Do not hardcode restaurant products, categories, prices, modifiers, offers, opening hours, or configurable business settings — these must come from data or configuration.
- Use `decimal` for all monetary values; never floating-point types.
- Store transactional timestamps in UTC.
- Do not introduce unnecessary NuGet or npm dependencies.
- Do not modify unrelated functionality.
- Never store credentials, payment secrets, or connection strings containing passwords in source control. Use user secrets, environment variables, or a secure secret store.

## Frontend Rules

- All frontend steps must follow [the design system](../docs/DESIGN-SYSTEM.md). Pink & White is final: primary #C42D79, header and page #FFFFFF, soft pink #FCE4EF, primary text #252525. Burgundy and Cream are no longer approved brand colours. This supersedes older prompts; changes require explicit project owner approval.
- Use standalone components, lazy-loaded feature routes, Angular Signals, RxJS, reactive forms, and strict TypeScript.
- Place code in the established folders: `core`, `shared`, `layouts`, `features/customer`, `features/admin`.
- Ensure all components are responsive (mobile, tablet, desktop) and accessible (semantic HTML, keyboard navigation, ARIA where required, sufficient contrast).

## Scope and Workflow

- Do not implement functionality outside the current development step.
- After implementation:
  1. Build the affected projects.
  2. Execute the relevant tests.
  3. Report actual verification results only — never claim unexecuted verification as successful.
  4. Update [docs/IMPLEMENTATION.md](../docs/IMPLEMENTATION.md) (roadmap checkboxes and development history) after completing each verified development step.
- Stop after completing the requested step.
