# Coding Standards — Sweet Cream & Grill

## 1. C# Standards

- PascalCase for types, methods, properties, and other public members.
- camelCase for local variables and parameters.
- Private fields: `_camelCase` (e.g. `_logger`); private static readonly fields follow the same convention.
- Nullable reference types enabled in every project; do not suppress warnings without justification.
- Prefer constructor dependency injection; avoid service locator patterns.
- Use `async`/`await` for all I/O; suffix asynchronous methods with `Async`.
- Avoid `async void` except for genuine event handlers.
- Avoid unnecessary static classes; static is acceptable for pure, stateless helpers.
- Never expose EF Core entities through APIs; use DTOs.
- Use explicit DTO mapping (hand-written mapping methods/extensions); no mapping library unless approved.
- Keep methods focused and readable; extract when a method has more than one responsibility.
- Avoid duplicate business logic; business rules live in Domain/Application only.
- Use structured logging with message templates: `_logger.LogInformation("Order {OrderId} accepted", orderId)` — no string interpolation in log messages.
- Log an exception once, where it is handled (centralized middleware); do not log and rethrow.
- Never log passwords, tokens, payment secrets, card data, or sensitive customer information.
- Validation and exceptions:
  - Input validation in the Application layer (`Validators`), returned as Problem Details validation errors.
  - Business rule violations raised as domain/application exceptions and translated centrally to Problem Details.
  - Use `decimal` for money and UTC for timestamps.

## 2. Angular Standards

- Standalone components only.
- Strict TypeScript and strict templates; avoid `any` (use `unknown` and narrow when necessary).
- Feature-based folders: `core`, `shared`, `layouts`, `features/customer`, `features/admin`.
- Lazy-load major feature areas (customer website, admin portal, and large sub-features).
- HTTP communication only inside dedicated services (no `HttpClient` in components).
- Angular Signals for appropriate local and shared state; RxJS for asynchronous streams.
- Reactive forms for all forms.
- Reusable UI components in `shared/components`.
- SCSS with shared design tokens (colours, spacing, typography, breakpoints) defined once.
- Mobile-first responsive layouts.
- Accessibility: semantic HTML, labelled form controls, keyboard navigation, visible focus, ARIA where required, sufficient contrast.
- No hardcoded API URLs; use relative `/api` paths (dev proxy) and environment configuration.
- Avoid duplicate API calls (share results, cache where appropriate).
- Keep component responsibilities focused; move logic into services.
- Component file naming follows the Angular CLI conventions of the existing project.

## 3. Testing Standards

- Unit tests (`SweetCreamAndGrill.UnitTests`) cover Domain and Application business rules.
- Integration tests (`SweetCreamAndGrill.IntegrationTests`) cover API and database behaviour.
- Critical ordering and payment workflows must be tested (pricing, modifiers, delivery rules, status transitions, idempotency).
- Structure tests with Arrange, Act, Assert.
- Test names describe behaviour: `MethodName_Scenario_ExpectedResult`.
- Test both successful and failure scenarios.
- Do not create meaningless tests solely to increase coverage.
- Angular components and services are tested with the existing Angular test setup (Vitest).
