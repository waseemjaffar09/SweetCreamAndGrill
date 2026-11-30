# Requirements — Sweet Cream & Grill

> Status: **Planned.** All requirements in this document describe planned functionality. None of them is implemented unless recorded as complete in [IMPLEMENTATION.md](IMPLEMENTATION.md).

## 1. Overview

Sweet Cream & Grill is an independent restaurant online ordering system for burgers, pizzas, wraps, desserts, milkshakes, and other food products. It is inspired by the reference website https://order.toasttab.com/online/sweets-town-1108-high-road and consists of:

- A customer-facing ordering website.
- A restaurant administrative portal.

## 2. Customer Website

| # | Requirement |
|---|-------------|
| C-01 | Restaurant branding and banner. |
| C-02 | Restaurant information (address, contact details, description). |
| C-03 | Delivery and collection selection. |
| C-04 | ASAP and scheduled ordering. |
| C-05 | Opening hours and availability display. |
| C-06 | Dynamic menu sections and categories. |
| C-07 | Featured products. |
| C-08 | Product search. |
| C-09 | Product images and descriptions. |
| C-10 | Product prices. |
| C-11 | Product availability and sold-out indicators. |
| C-12 | Product customization. |
| C-13 | Product size and variant selection. |
| C-14 | Required and optional modifier groups (with minimum/maximum selections). |
| C-15 | Additional toppings and extras. |
| C-16 | Meal deals and combo products. |
| C-17 | Quantity selection. |
| C-18 | Special instructions per item. |
| C-19 | Shopping basket. |
| C-20 | Discount and promotional codes. |
| C-21 | Guest checkout. |
| C-22 | Optional customer registration and login. |
| C-23 | Customer delivery addresses. |
| C-24 | Delivery postcode validation. |
| C-25 | Minimum order amount. |
| C-26 | Delivery charge calculation. |
| C-27 | Payment processing. |
| C-28 | Order confirmation. |
| C-29 | Order status tracking. |
| C-30 | Previous orders for registered customers. |
| C-31 | Allergen information. |
| C-32 | Responsive mobile, tablet, and desktop layouts. |

## 3. Restaurant Admin Portal

| # | Requirement |
|---|-------------|
| A-01 | Secure administrator login. |
| A-02 | Role-based access control. |
| A-03 | Dashboard and sales summary. |
| A-04 | Menu management. |
| A-05 | Category and subcategory management. |
| A-06 | Product management. |
| A-07 | Product image management. |
| A-08 | Product variant management. |
| A-09 | Reusable modifier group management. |
| A-10 | Modifier option management. |
| A-11 | Product availability management. |
| A-12 | Featured product management. |
| A-13 | Deals and promotional code management. |
| A-14 | Live incoming orders. |
| A-15 | Audible new-order notification. |
| A-16 | Order acceptance and rejection. |
| A-17 | Order preparation status. |
| A-18 | Collection and delivery status management. |
| A-19 | Order cancellation and refund management. |
| A-20 | Opening hours management. |
| A-21 | Special opening hours and temporary closures. |
| A-22 | Delivery zone and postcode management. |
| A-23 | Delivery charges and minimum order configuration. |
| A-24 | Restaurant information and branding settings. |
| A-25 | Customer management. |
| A-26 | Basic sales and order reporting. |

## 4. Business Configuration

The system initially supports a **single restaurant location**. The data model must not prevent future support for additional locations, but multi-location features are out of scope.

Proposed defaults (configurable where appropriate, never hardcoded in business logic):

| Setting | Default |
|---------|---------|
| Currency | GBP |
| Currency symbol | £ |
| Restaurant time zone | Europe/London |
| Country | United Kingdom |
| Order types | Delivery, Collection |

Products, categories, prices, modifiers, offers, opening hours, delivery zones, delivery charges, and minimum order amounts are managed through the admin portal and stored as data.

### Payment Provider

**Stripe** is the proposed payment provider, **subject to confirmation**. Payment secrets must never be stored in source control. Card data is handled by the payment provider and never stored by the application.

## 5. Non-Functional Requirements

| # | Requirement | Notes |
|---|-------------|-------|
| N-01 | Security | HTTPS, secure authentication, role-based authorization, input validation, protection against common web vulnerabilities (OWASP Top 10), secrets kept out of source control. |
| N-02 | Maintainability | Clean Architecture, feature-based organization, consistent coding standards. |
| N-03 | Scalability | Stateless API design; modular monolith that can evolve without architectural rewrites. |
| N-04 | Responsive design | Mobile-first layouts for mobile, tablet, and desktop. |
| N-05 | Accessibility | Target WCAG 2.2 AA: semantic HTML, keyboard navigation, ARIA where required, sufficient contrast. |
| N-06 | Performance | Lazy-loaded routes, optimized images, efficient queries, appropriate caching of public menu data. |
| N-07 | Search engine optimization | Meaningful titles and metadata; Angular SSR planned for the customer website. |
| N-08 | Structured application logging | Structured logs with correlation of requests; no sensitive data in logs. |
| N-09 | Centralized exception handling | Consistent error responses (Problem Details) from the API. |
| N-10 | Data integrity | Server-side validation and price calculation, transactional order creation, referential integrity. |
| N-11 | Customer data privacy | UK GDPR compliance; minimal personal data collection; secure storage. |
| N-12 | Automated testing | Unit tests for domain/application logic; integration tests for API endpoints. |
