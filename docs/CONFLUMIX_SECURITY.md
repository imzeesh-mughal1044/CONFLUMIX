# Conflumix Security

> **Configuration12 release gate,1January2027:** Accepted/local96=23/71/2;247=6/1/174/35/31. Live main currently has stale5/2matrix status and lost accepted observability/evidence. No global control activation or comprehensive compliance is certified. [Configuration12 final integration/release gates](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027).

## BE-DON-01 security implementation (2026-12-18)

Applied migration `20261218054915` adds private owner-RLS profile/document tables, creator-composite FK and narrowly scoped runtime operations, with no browser grants or organization-bucket policies. Real tests passed cross-account file read/removal denial, private bytes/no-store/nosniff, direct Storage denial, stale-write/concurrent-create controls, suspension restrictions and eight restricted-login RLS/constraint assertions. All temporary rows/files were removed. Existing three unrelated security-advisor findings remain outside this group. [Evidence](database/BE_DON_01_VERIFICATION.md).

## Shared notification isolation (2026-12-17)

Two authenticated accounts verified recipient-isolated retrieval and updates, other-recipient single-read 404, batch no-op, bounded inputs and retained read history. Client generation guards discard stale account responses; broadcast carries no private payload. Browser roles remain unable to SELECT notifications; private product media is unchanged. [Evidence and limits](database/SHARED_NAVIGATION_NOTIFICATION_VERIFICATION.md).

## RELAY non-holding direct checkout (2026-12-14)

Opening a direct quote performs no reservation or stock mutation. Final order submission checks the server-resolved buyer, active professional seller/listing, quantity, destination, shipping version, eligible payment method and exact quoted total inside a serializable database transaction. The internal reservation is created and consumed before commit, retaining existing transaction references and uniqueness constraints. Accepted-offer holds remain separate. No browser role grant or secret exposure changed. [Verification](database/BE_RUS_07_VERIFICATION.md).

## RELAY shipment tracking follow-up (2026-12-13)

The embedded seller controls still call the existing bearer-authenticated, owner-scoped, version-checked shipment endpoint; rendering a button grants no privilege. Buyer tracking receives only buyer-scoped events and estimates, never seller-only recipient/contact/address fields. Authenticated cross-role reads of the existing demo order returned 404. The shipment estimate fix and notification deep link added no browser table grants or payment exposure. [Evidence](database/BE_RUS_07_VERIFICATION.md).

## Professional RELAY checkout eligibility correction (2026-12-13)

New professional direct reservations and accepted-offer commitments require a seller-owned active RELAY store, shipping policy, delivery option and COD or configured Safepay. Checkout checks the buyer-owned held reservation, fulfillment, payment method, shipping version, total and stock again before order creation. A seller-only version-checked commercial-settings endpoint repairs older listings without writing reservation/agreed-price records; buyer and cross-seller requests cannot use it. No browser table grants, payment credentials or new provider integration were added. [Evidence](database/BE_RUS_06_VERIFICATION.md).

## BE-RUS-04 public RELAY and saved-listing boundary (2026-12-12)

Public discovery/detail/media require active listings, active RELAY seller participation and store. All filters are bounded, parameterized and sorted by a fixed allowlist before pagination. Private product media remains in the private bucket and is served through the ASP.NET proxy; no Storage or table privilege was broadened. Saved listing GET/PUT/DELETE requires a validated bearer identity and active account, and every row is constrained by the server-resolved account ID. Anonymous saved retrieval returned 401; the approved demo account passed save/list/remove persistence. Cross-account runtime isolation still needs a second authenticated account. [Evidence](database/BE_RUS_04_VERIFICATION.md).

## Shared notification boundary (2026-12-12)

All notification API reads and updates require a verified bearer identity and active account, then constrain SQL by the server-resolved recipient ID. Read operations are idempotent, inputs are bounded, and unsafe stored deep links are omitted. The private notification table remains unavailable to browser roles. Anonymous list/count returned 401; an unknown notification ID returned 404. Cross-account runtime isolation remains to be verified with a second approved account. [Evidence and limits](database/SHARED_NOTIFICATION_HANDOVER.md).

## RELAY seller analytics boundary (2026-12-12)

The new seller analytics GET requires the existing JWT, active RELAY seller participation, store and category setup. The API determines seller identity; SQL limits observations to that seller and rejects unknown/date-invalid filters. Private listing records move only from ASP.NET Core to internal FastAPI; the browser receives aggregates. The bounded source is read only and uses existing restricted database privileges. No seller ID, private business-table grant or credential is exposed to the browser. [Evidence](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-03 seller listing controls (2026-12-12)

Management retrieval and mutations reuse validated bearer authentication, active RELAY seller participation/store/category authorization, owner predicates, parameterized SQL, bounded inputs, fixed sort allowlist and version checks. Deactivation/reactivation lock the owned row; unused draft removal is a guarded soft withdrawal. Hosted query shape was inspected. Authenticated owner actions and a different seller's 404 read/mutation rejection passed; the temporary test listings and media were cleaned up. [Evidence](database/BE_RUS_03_VERIFICATION.md).

## BE-RUS-01 marketplace isolation (2026-12-11)

Second-mode activation requires a validated bearer identity, an existing eligible seller workspace and an active different mode; it locks the owned seller row and rejects suspended/withdrawn target participation. Category reads/writes resolve the owned active participation and matching store, use mode-filtered reference IDs and a version-locked transaction. Hosted private-schema privileges were not broadened. Authenticated cross-seller and cross-mode runtime tests remain pending; see [verification](database/BE_RUS_01_VERIFICATION.md).

## BE-NPM-10 seller analytics checkpoint (2026-12-11)

Private TROVE analytics are extracted only after seller-store authorization and optional product ownership validation. Source reads are bounded, parameterized and snapshot-consistent; the browser receives aggregates through the API, not direct access to private tables or FastAPI. Anonymous access is rejected. Authenticated ownership acceptance remains outstanding; see [verification](database/BE_NPM_10_VERIFICATION.md).

## BE-NPM-09 verified feedback checkpoint (2026-12-11)

TROVE reviews and return requests use validated account identity, order-item ownership, completed/delivered/payment-state eligibility, seller-store authorization, parameterized SQL, bounded text and reason inputs, row locks, unique constraints and transactional notifications. Public review responses mask non-public reviewer identity and omit private order/payment data. A return request or seller decision never asserts a refund or physical return. Actual checks and remaining verification are in the [security implementation tracker](security/SECURITY_IMPLEMENTATION_TRACKER.md) and [verification record](database/BE_NPM_09_VERIFICATION.md).

## BE-NPM-08 purchase and payment checkpoint (2026-12-09)

The TROVE cart, checkout and order endpoints require a validated Supabase JWT,
resolve immutable account ownership on the server, and use parameterized SQL.
Checkout rechecks listing eligibility and money in a serializable transaction;
stock updates are conditional and a buyer/checkout-key unique index prevents
duplicate orders. Seller order access resolves the owned TROVE store. COD is
`not_collected` until a seller records offline cash after completion.

Safepay is sandbox-only and the API secret stays in .NET user-secrets. The
webhook uses HMAC-SHA512 over the raw body with constant-time comparison,
rejects an absent signing secret with 503 and persists signed event IDs in a
private table with a unique constraint. No browser role can SELECT the payment
tables. Payment confirmation additionally checks the provider tracker, PKR
amount and currency through a server-to-server call. A return URL alone cannot
confirm payment. The optional tunnel helper returns 404 outside the webhook
route. A Sandbox webhook secret and route-only HTTPS tunnel are configured;
the public route rejects unsigned requests with 401 and unrelated routes with
404. One real Sandbox test-card payment was confirmed through the provider
reporter and persisted. A genuine provider-originated webhook remains
unobserved, so provider delivery is not an accepted test result.

Build/typecheck, authenticated concurrent COD checkout, stale fulfillment and
duplicate settlement rejection, synthetic signed webhook replay, provider
reporter recovery, unauthenticated endpoint 401, HTTPS tunnel isolation and
payment-table grant checks have been run. A direct browser visual pass and
genuine provider-originated webhook delivery remain unverified. The runtime
role deliberately has no DELETE grant on private payment tables; bounded test
cleanup used the database-owner management connection and exact row guards.

> Source: `Conflumix_Security.docx`. This is the team's security checklist for the Computer Networks project. Its controls are requirements and review items; their presence here does not establish that they are implemented or verified.

## 1. SECURE DEVELOPMENT & CODE HYGIENE

### 1.1 Secure by Design

- Consider security requirements during every stage of application development.
- Review potential security risks before implementing new features.
- Address identified security weaknesses before releasing the application.

### 1.2 Principle of Least Privilege

- Give users and application services only the permissions required for their tasks.
- Restrict unnecessary administrative and database privileges.
- Review existing permissions and remove unnecessary access.

### 1.3 Server-Side Validation

- Validate all incoming requests on the backend.
- Do not rely only on React forms or frontend validation.
- Reject invalid or unauthorized requests before processing application data.

### 1.4 Secure Coding Standards

- Follow established security practices for React, C#, Python, and database development.
- Use existing framework security features instead of unnecessary custom implementations.
- Review source code for insecure practices and potential vulnerabilities.

### 1.5 AI-Generated Code Review

- Review AI-generated code before integrating it into the application.
- Check generated code for security vulnerabilities and incorrect implementations.
- Test important functionality before approving AI-generated changes.

### 1.6 No Hardcoded Credentials

- Keep passwords, API keys, and database credentials outside source code.
- Use environment variables or secure application configuration for sensitive values.
- Check existing project files for accidentally hardcoded credentials.

### 1.7 Error Handling

- Display simple and appropriate error messages to users.
- Prevent stack traces and internal implementation details from appearing in responses.
- Record necessary technical error information in protected server logs.

### 1.8 Code Review

- Review important source code changes before merging them into the project.
- Pay particular attention to authentication, authorization, and database operations.
- Resolve identified security issues before approving changes.

### 1.9 Environment Separation

- Maintain separate configurations for development, testing, and production.
- Avoid using production credentials and private user data during development.
- Ensure development and debugging settings are disabled in production.

### 1.10 Security Requirements Tracking

- Maintain a checklist of the application's security requirements.
- Record the implementation and verification status of each security control.
- Review outstanding security requirements before deployment.

## 2. INJECTION & INPUT SECURITY

### 2.1 SQL Injection Protection

- Use parameterized SQL queries or safe ORM methods for database operations.
- Avoid constructing SQL queries by concatenating user input.
- Review existing database queries for unsafe input handling.

### 2.2 NoSQL Injection Protection

- If NoSQL services are used, validate incoming query structures and values.
- Use safe query builders instead of accepting unrestricted user-defined queries.
- Reject unexpected query operators and unsupported input structures.

### 2.3 XSS Protection (Cross-Site Scripting)

- Treat user-generated content as untrusted information.
- Escape output according to the context in which it is displayed.
- Sanitize permitted HTML before rendering it in the browser.

### 2.4 DOM-Based XSS Protection

- Preserve React's automatic escaping of user-generated text.
- Avoid inserting untrusted information directly into the browser DOM.
- Restrict unsafe HTML rendering and review existing DOM manipulation code.

### 2.5 CSRF Protection (Cross-Site Request Forgery)

- Protect state-changing requests that use cookie-based authentication with appropriate CSRF controls.
- Use existing framework anti-forgery features where applicable.
- Verify that unauthorized cross-site requests cannot modify application data.

### 2.6 Command Injection Protection

- Avoid constructing operating system commands using raw user input.
- Prefer existing application libraries instead of executing system commands.
- Validate permitted arguments when external command execution is necessary.

### 2.7 SSTI Protection (Server-Side Template Injection)

- Keep server-side template definitions separate from user-provided information.
- Never compile or execute user input as template expressions.
- Review existing template processing features where applicable.

### 2.8 SSRF Protection (Server-Side Request Forgery)

- Restrict server-side requests to approved external destinations.
- Block unauthorized requests to internal services and private network addresses.
- Validate user-provided URLs and redirected destinations before accessing them.

### 2.9 Path Traversal Protection

- Avoid using unrestricted user-provided file paths.
- Verify that resolved file paths remain inside approved storage directories.
- Reject requests attempting to access unauthorized files or directories.

### 2.10 XML External Entity Protection (XXE)

- If XML processing is used, disable external entity resolution and unsafe DTD processing.
- Use securely configured XML parsing libraries.
- Reject unsupported or unsafe XML documents.

### 2.11 Input Allowlisting

- Define accepted input types, formats, ranges, and values for application fields.
- Accept only inputs that meet the defined validation requirements.
- Reject unexpected values and unsupported input formats.

### 2.12 Input Length Limits

- Define appropriate minimum and maximum lengths for input fields.
- Reject oversized inputs before performing expensive processing.
- Apply input length restrictions on both frontend and backend.

### 2.13 File Upload Validation

- Validate uploaded file extensions, MIME types, and actual file signatures.
- Apply appropriate maximum file size restrictions.
- Reject unsupported, invalid, or potentially unsafe files.

### 2.14 HTML Sanitization

- Sanitize user-generated HTML where rich-text content is supported.
- Remove unsafe scripts, event handlers, and unsupported HTML elements.
- Use trusted sanitization libraries instead of custom filtering methods.

### 2.15 ReDoS Protection

- Review existing regular expressions for patterns that may cause excessive processing.
- Apply input length limits before regular expression validation.
- Use safe regular expressions and execution timeouts where supported.

### 2.16 Request Content-Type Validation

- Define accepted content types for existing API endpoints.
- Reject unsupported or unexpected request content types.
- Validate request bodies according to their declared and expected formats.

### 2.17 HTTP Method Validation

- Allow only the HTTP methods required by each API endpoint.
- Reject unsupported methods using appropriate HTTP responses.
- Ensure state-changing operations are not performed through GET requests.

### 2.18 Mass Assignment Protection

- Explicitly define which fields users are permitted to submit or modify.
- Use dedicated request models or DTOs for incoming application data.
- Prevent users from modifying restricted properties such as roles and account permissions.

## 3. AUTHENTICATION & IDENTITY SECURITY

### 3.1 Secure User Registration

- Validate all required registration information before creating user accounts.
- Apply appropriate restrictions to prevent automated registration abuse.
- Prevent users from assigning themselves unauthorized roles during registration.

### 3.2 Strong Password Policy

- Define appropriate minimum and maximum password lengths.
- Reject commonly used or compromised passwords where supported.
- Apply password requirements consistently during registration and password changes.

### 3.3 Password Hashing

- Store passwords using Argon2id or an appropriately configured bcrypt implementation.
- Never store user passwords in plain text or reversible encryption.
- Use trusted password-hashing libraries instead of custom hashing methods.

### 3.4 Password Salt

- Use a unique cryptographic salt for each stored password.
- Allow the trusted password-hashing library to generate and manage salts.
- Avoid using fixed or shared salts across user accounts.

### 3.5 Long Password DoS Protection

- Define a reasonable maximum password length.
- Validate password length before performing computationally expensive hashing.
- Reject excessively long passwords without unnecessary processing.

### 3.6 Multi-Factor Authentication (MFA)

- Require additional authentication for sensitive accounts and operations where applicable.
- Use trusted authentication services or existing framework features.
- Verify that protected operations cannot bypass required MFA checks.

### 3.7 Email Verification

- Verify user email ownership during account registration.
- Use secure, expiring verification tokens or links.
- Restrict features requiring verified accounts until email verification is completed.

### 3.8 Secure Password Reset

- Generate secure, random, single-use password-reset tokens.
- Apply appropriate expiration periods to password-reset links.
- Invalidate reset tokens after use and revoke existing sessions after a successful password reset.

### 3.9 Login Rate Limiting

- Restrict repeated login attempts within a defined period.
- Apply appropriate account-based and IP-based request limits.
- Monitor repeated authentication failures for possible brute-force activity.

### 3.10 Account Lockout Protection

- Apply temporary restrictions after repeated unsuccessful login attempts.
- Avoid permanent account lockouts that could be abused by unauthorized users.
- Provide a secure way for legitimate users to recover account access.

### 3.11 Session Management

- Use secure session identifiers or trusted authentication mechanisms.
- Manage authenticated sessions through existing backend security features.
- Prevent unauthorized access through invalid or expired sessions.

### 3.12 Session Expiration

- Define appropriate idle and absolute session expiration periods.
- Enforce session expiration through the backend.
- Require users to authenticate again when their sessions expire.

### 3.13 Session Invalidation

- Invalidate authenticated sessions when users log out.
- Revoke existing sessions after password changes or important security events.
- Ensure invalidated sessions cannot access protected application resources.

### 3.14 Session Fixation Protection

- Generate new session identifiers after successful authentication.
- Renew session identifiers when user privileges change.
- Prevent previously issued session identifiers from being reused after renewal.

### 3.15 Secure Cookie Attributes

- Configure authentication cookies with HttpOnly and Secure attributes.
- Apply appropriate SameSite settings according to application requirements.
- Review cookie configurations before deploying the application.

### 3.16 JWT Security

- If JWT authentication is used, verify token signatures before accepting requests.
- Validate token expiration, issuer, audience, and permitted signing algorithms.
- Reject invalid, expired, or incorrectly signed tokens.

### 3.17 JWT Secret Management

- Store JWT signing keys in secure backend configuration.
- Restrict access to signing keys and prevent frontend exposure.
- Support secure key rotation and replace compromised signing keys.

### 3.18 Refresh Token Security

- Use secure, expiring, and revocable refresh tokens where applicable.
- Rotate refresh tokens and detect unauthorized token reuse.
- Revoke affected token sessions when suspicious reuse is detected.

### 3.19 Token Revocation

- Provide a mechanism to revoke compromised or invalid authentication tokens.
- Revoke relevant tokens after logout, password changes, or security incidents.
- Verify that revoked tokens cannot access protected resources.

### 3.20 No Sensitive LocalStorage Tokens

- Avoid storing sensitive authentication tokens in localStorage or sessionStorage.
- Use secure authentication storage appropriate to the existing application architecture.
- Review frontend code for unnecessarily exposed session credentials.

### 3.21 Reauthentication for Sensitive Actions

- Require renewed authentication before critical account or administrative operations.
- Verify the user's identity before changing sensitive account information.
- Prevent sensitive operations when the required reauthentication has not been completed.

## 4. AUTHORIZATION & ACCESS CONTROL

### 4.1 Role-Based Access Control (RBAC)

- Define permissions according to existing application user roles.
- Assign users only the permissions required for their responsibilities.
- Enforce role-based restrictions through the backend.

### 4.2 Server-Side Permissions

- Verify user permissions before performing protected operations.
- Do not rely on frontend buttons or navigation restrictions for security.
- Reject requests when the authenticated user lacks the required permissions.

### 4.3 BOLA/IDOR Protection

- Verify resource ownership and access permissions whenever an object ID is used.
- Prevent users from accessing another user's private records by changing resource identifiers.
- Apply object-level authorization to viewing, updating, deleting, and downloading records.

### 4.4 Broken Function-Level Authorization Protection

- Restrict privileged application functions to authorized roles.
- Verify permissions before executing administrative or restricted API operations.
- Prevent ordinary users from accessing privileged functions through direct API requests.

### 4.5 Object Property-Level Authorization

- Define which database fields users are permitted to view or modify.
- Exclude restricted properties from unauthorized API responses.
- Prevent users from changing protected fields through submitted requests.

### 4.6 Row-Level Security (RLS)

- Apply database-level row access policies where supported.
- Restrict access to records according to user ownership and authorized permissions.
- Verify that users cannot retrieve private records belonging to other accounts.

### 4.7 Administrative Access Protection

- Restrict administrative dashboards and functions to authorized accounts.
- Verify administrative permissions on the backend before performing sensitive actions.
- Prevent ordinary users from accessing restricted administrative endpoints.

### 4.8 Ownership Verification

- Verify resource ownership or explicitly granted access before performing protected operations.
- Apply ownership checks to viewing, updating, deleting, and downloading private records.
- Reject unauthorized requests even when valid resource identifiers are provided.

### 4.9 Permission Checks on Every API

- Independently verify permissions for every protected API request.
- Avoid relying on previous requests or frontend access restrictions.
- Return appropriate authorization errors when access is denied.

### 4.10 Privilege Escalation Protection

- Prevent users from assigning themselves higher roles or permissions.
- Restrict role and permission changes to explicitly authorized accounts.
- Review account update endpoints for unauthorized privilege changes.

### 4.11 Default Deny Policy

- Deny access to protected resources unless permission is explicitly granted.
- Define access requirements for new application features and endpoints.
- Ensure missing or invalid permission configurations do not grant unauthorized access.

### 4.12 Permission Separation

- Maintain separate permissions for users, moderators, administrators, and service accounts where applicable.
- Avoid sharing administrative privileges with ordinary application accounts.
- Review existing role configurations to prevent unnecessary permission overlap.

## 5. API & BACKEND SECURITY

### 5.1 API Authentication

- Require valid authentication for all protected API endpoints.
- Verify authentication credentials before processing protected requests.
- Reject requests containing missing, invalid, or expired credentials.

### 5.2 API Authorization

- Verify user permissions independently for every protected API request.
- Apply role-based and resource-level authorization where required.
- Prevent authenticated users from performing operations outside their permissions.

### 5.3 API Rate Limiting

- Apply appropriate request limits across existing API endpoints.
- Use stricter limits for authentication and other sensitive operations.
- Reject excessive requests using appropriate rate-limit responses.

### 5.4 API Request Size Limits

- Define maximum request body sizes for existing API endpoints.
- Reject oversized payloads before unnecessary processing.
- Apply appropriate size restrictions through backend and hosting configurations.

### 5.5 API Schema Validation

- Define expected request and response structures for existing APIs.
- Validate required fields, data types, and permitted values before processing requests.
- Reject malformed requests and prevent unexpected information from appearing in responses.

### 5.6 API Version Control

- Maintain controlled versions of existing API endpoints where applicable.
- Document important changes to API request and response structures.
- Retire unsupported API versions when they are no longer required.

### 5.7 API Inventory Management

- Maintain a documented list of active application endpoints.
- Review existing APIs for unused, outdated, or forgotten endpoints.
- Remove or disable endpoints that are no longer required.

### 5.8 API Error Protection

- Return appropriate error messages without exposing internal implementation details.
- Prevent database errors, stack traces, and credentials from appearing in API responses.
- Keep necessary technical error information in protected backend logs.

### 5.9 API Key Security

- Store private API keys in secure backend configuration.
- Restrict API key permissions according to integration requirements.
- Ensure private API keys are not exposed in React files or public repositories.

### 5.10 Replay Attack Protection

- Use appropriate replay protection for sensitive API operations.
- Apply timestamps, nonces, or short-lived credentials where required.
- Reject unauthorized repeated or outdated requests where applicable.

### 5.11 Idempotency Protection

- Prevent duplicate processing of sensitive application operations.
- Use idempotency keys or existing database constraints where appropriate.
- Verify that repeated requests do not create unintended duplicate records or transactions.

### 5.12 Mass Request Protection

- Restrict excessive bulk operations and large record retrieval requests.
- Apply pagination and appropriate maximum record limits.
- Verify user permissions before processing bulk data operations.

### 5.13 Sensitive Business Flow Protection

- Identify important application operations that could be abused through automation.
- Apply appropriate request limits and verification to sensitive workflows.
- Prevent users from bypassing required steps or restrictions in existing business processes.

### 5.14 Unsafe Third-Party API Protection

- Treat information received from external APIs as untrusted data.
- Validate third-party responses before processing or storing them.
- Handle external service failures without exposing private application information.

### 5.15 HTTP Response Security

- Return only the information required by the requested application feature.
- Prevent credentials, restricted database fields, and internal configuration from appearing in responses.
- Use appropriate HTTP status codes and response content types.

### 5.16 API Documentation Protection

- Restrict private API documentation to authorized project members.
- Disable unnecessary internal testing endpoints in production.
- Ensure API documentation does not expose credentials or confidential configuration.

## 6. DATABASE & DATA SECURITY

### 6.1 Parameterized Database Queries

- Use parameterized queries or safe ORM methods for database operations.
- Avoid directly concatenating user input into database queries.
- Review existing database access code for unsafe query construction.

### 6.2 Database Access Restrictions

- Restrict direct database access to authorized application services and administrators.
- Avoid exposing database ports directly to the public internet.
- Review existing database and hosting access configurations.

### 6.3 Database Least Privilege

- Give database accounts only the permissions required for their operations.
- Separate application database permissions from administrative permissions where practical.
- Remove unnecessary database privileges from existing accounts.

### 6.4 Database Encryption at Rest

- Use available database or hosting encryption features for sensitive stored information.
- Encrypt database backups containing confidential or personal information.
- Protect encryption keys from unauthorized access.

### 6.5 Encryption in Transit

- Use encrypted connections between backend services and databases.
- Enable secure database connection settings where supported.
- Verify server certificates and avoid unnecessary unencrypted database connections.

### 6.6 Sensitive Data Minimization

- Store only the information required by existing application features.
- Avoid collecting unnecessary personal or confidential information.
- Review existing database fields for unnecessary sensitive data storage.

### 6.7 Sensitive Data Masking

- Mask sensitive information when full values are not required.
- Restrict access to complete sensitive values to authorized users.
- Prevent unnecessary personal information from appearing in application responses and reports.

### 6.8 Database Row-Level Security

- Apply record-level database access policies where supported.
- Restrict database records according to user ownership and authorized permissions.
- Test existing policies to ensure private records cannot be accessed without permission.

### 6.9 Database Audit Logging

- Record important database changes and administrative operations where supported.
- Include relevant action details, timestamps, and responsible accounts.
- Avoid recording passwords, credentials, or unnecessary confidential information.

### 6.10 Database Backup Security

- Restrict database backup access to authorized project members and services.
- Protect backup files against unauthorized modification and disclosure.
- Store backups using secure storage and appropriate encryption.

### 6.11 Backup Restoration Testing

- Verify that existing database backups are available and usable.
- Test database restoration using an appropriate non-production environment.
- Confirm that important application records can be recovered successfully.

### 6.12 Database Connection Security

- Store database connection strings and credentials in secure backend configuration.
- Prevent database credentials from appearing in frontend code or public repositories.
- Review existing database connection settings for insecure configurations.

### 6.13 Transaction Integrity

- Use database transactions for operations involving multiple related data changes.
- Roll back incomplete transactions when an operation fails.
- Verify that critical operations do not leave inconsistent or incomplete records.

### 6.14 Data Retention Policy

- Define appropriate retention periods for personal and sensitive application information.
- Avoid retaining outdated records without a valid application requirement.
- Review existing stored information according to defined retention requirements.

### 6.15 Secure Data Deletion

- Verify user permissions before deleting protected application records.
- Remove unnecessary data according to defined retention and deletion procedures.
- Handle related records and retained backups according to applicable deletion requirements.

### 6.16 Database Migration Security

- Review database schema changes before applying migrations.
- Maintain appropriate backups before performing significant database changes.
- Test migrations in a non-production environment before applying them to production.

### 6.17 No Sensitive Data Exposure

- Return only authorized and necessary database fields through application responses.
- Exclude password hashes, private credentials, and restricted personal information.
- Review database queries and API response models for unintended sensitive data exposure.

## 7. FILE UPLOAD SECURITY

### 7.1 File Type Validation

- Validate the file extension and MIME type of every uploaded file on the backend.
- Allow only file formats required by the application, such as supported product images, listing photos and task attachments.
- Reject unsupported file types, executable files and potentially dangerous formats.
- Do not trust the file extension or MIME type provided by the browser.

### 7.2 File Signature Verification

- Verify the actual file signature (magic bytes) wherever supported.
- Compare the detected file format with the declared extension and MIME type.
- Reject files whose actual content does not match their declared format.
- Do not assume that a file is safe merely because it has an approved extension.

### 7.3 File Size Restrictions

- Set maximum file sizes for each supported upload category.
- Validate file size on both the frontend and backend.
- Reject oversized files before storing or processing them.
- Apply appropriate limits to the number of files uploaded in a single request.

### 7.4 Secure File Naming

- Generate a unique random filename for every uploaded file.
- Do not use user-provided filenames directly as storage paths.
- Preserve the validated file extension where required.
- Prevent filename collisions and attempts to overwrite existing files.

### 7.5 Secure File Storage

- Store uploaded files in an appropriate storage location rather than exposing server directories publicly.
- Use private storage for files that contain personal, confidential or supporting information.
- Keep storage credentials and configuration on trusted backend services.
- Do not expose internal storage paths or credentials in frontend responses.

### 7.6 Malware and Unsafe File Detection

- Scan uploaded files for malware where scanning facilities are available.
- Reject files identified as malicious or unsafe.
- Do not treat unscanned files as verified or safe.
- Prevent potentially unsafe files from being processed or distributed before required security checks.

### 7.7 File Download Authorization

- Require authentication before accessing protected files.
- Verify file ownership or the user's authorized relationship with the associated marketplace record.
- Prevent users from downloading another user's private attachments by changing file IDs or URLs.
- Use restricted or time-limited download links where supported.

### 7.8 Directory Traversal Protection

- Normalize and validate file paths before accessing stored files.
- Reject filenames or paths containing directory traversal patterns.
- Do not allow user input to determine unrestricted server file locations.
- Restrict file operations to approved storage directories.

### 7.9 Marketplace File Association

- Associate uploaded files with the correct user and marketplace record.
- Validate that product images belong to the relevant TROVE or RELAY listing.
- Verify that task attachments are associated with the correct FORGE task.
- Verify that supporting documents are associated with the correct HAVEN organization, need or contribution.
- Prevent users from attaching files to records they do not own or have permission to manage.

## 8. FRONTEND SECURITY

### 8.1 Cross-Site Scripting (XSS) Protection

- Escape user-generated content before displaying it in the React interface.
- Use React's standard rendering mechanisms for displaying text.
- Avoid dangerouslySetInnerHTML unless absolutely necessary and the content has been securely sanitized.
- Prevent user-submitted scripts or HTML from executing in the browser.

### 8.2 DOM-Based XSS Protection

- Avoid inserting untrusted input directly into the DOM.
- Do not use unsafe DOM manipulation with user-controlled values.
- Validate and sanitize data before using it in browser-rendered content.
- Review frontend components that display user descriptions, comments, messages and marketplace listings.

### 8.3 Content Security Policy (CSP)

- Configure a Content Security Policy appropriate for the Next.js application.
- Restrict scripts, styles, images and network connections to trusted sources.
- Avoid unsafe CSP directives unless they are required and their risks have been reviewed.
- Test the policy to ensure that legitimate application functionality continues working.

### 8.4 Security Header Configuration

- Configure appropriate security headers for the deployed frontend and backend.
- Use CSP frame-ancestors or X-Frame-Options to prevent unauthorized framing.
- Enable other relevant browser security headers through the existing hosting or application configuration.
- Verify that the expected headers are present in production responses.

### 8.5 Clickjacking Protection

- Prevent unauthorized websites from embedding protected application pages.
- Configure appropriate framing restrictions through CSP or X-Frame-Options.
- Verify that sensitive account and administrative pages cannot be framed by untrusted websites.

### 8.6 Secure Cookie Configuration

- Set authentication cookies with the HttpOnly attribute wherever cookie-based authentication is used.
- Set the Secure attribute for cookies transmitted over HTTPS.
- Configure an appropriate SameSite policy based on the application's authentication flow.
- Review cookie expiration and session handling to prevent unnecessary session persistence.

### 8.7 Browser Storage Protection

- Avoid storing service-role keys, database credentials or privileged secrets in browser storage.
- Avoid storing sensitive authentication tokens in insecure browser storage.
- Follow the configured Supabase Auth session-management approach.
- Review frontend code for unnecessary storage of personal or confidential information.

### 8.8 Clipboard Access Security

- Request clipboard access only after an explicit user interaction.
- Copy only the information required for the requested operation.
- Avoid copying passwords, authentication tokens or other confidential information unnecessarily.
- Handle clipboard permission failures without exposing sensitive data.

### 8.9 Frontend Authorization Separation

- Do not rely on hidden buttons, disabled controls or frontend route restrictions as security controls.
- Enforce authentication and authorization through the backend for protected operations.
- Prevent users from accessing restricted functions by manually changing frontend routes or request parameters.
- Display only the interface elements appropriate to the user's assigned role.

## 9. SECRETS & ENVIRONMENT VARIABLES

### 9.1 Secret Identification

- Review the codebase for hardcoded passwords, API keys, database credentials and private tokens.
- Identify secrets used by the Next.js frontend, ASP.NET Core API and Python analytics service.
- Separate public configuration values from confidential credentials.
- Remove unnecessary credentials and unused API keys.

### 9.2 Environment Variable Configuration

- Store private credentials in protected environment variables or an approved secrets-management facility.
- Load backend secrets through the ASP.NET Core configuration system.
- Load Python analytics service credentials through its backend configuration.
- Use Vercel environment variables for the frontend configuration that is appropriate to expose or require during its build and runtime.

### 9.3 Frontend Secret Protection

- Never include database passwords, service-role keys or private API credentials in frontend code.
- Do not expose private values through NEXT_PUBLIC_ environment variables or other client-accessible configuration.
- Review compiled frontend files and browser network requests for accidentally exposed secrets.
- Keep privileged operations and secret-dependent logic on trusted backend services.

### 9.4 Supabase Key Protection

- Never expose the Supabase service-role key in the frontend.
- Use the appropriate Supabase publishable or anonymous key for approved client-side operations.
- Keep privileged Supabase credentials restricted to trusted backend services.
- Enforce appropriate database access policies, including Row Level Security (RLS) where applicable.
- Verify that frontend-accessible keys cannot bypass the intended database access restrictions.

### 9.5 Git and Repository Protection

- Exclude .env, .env.local and other secret-containing files from version control.
- Configure .gitignore to prevent accidental secret-file commits.
- Review repository changes before committing or pushing code.
- Never include passwords, tokens or private keys in source code, documentation or example configuration files.

### 9.6 Environment Separation

- Maintain separate credentials for development, testing and production.
- Do not reuse development database passwords or API keys in production.
- Verify that each environment connects only to its intended services and databases.
- Prevent test configuration from being included in production builds.

### 9.7 Secret Access Control

- Grant access to credentials only to services and team members that require them.
- Apply least-privilege permissions to API keys and database accounts.
- Avoid sharing production secrets through public repositories, messages or unsecured documents.
- Restrict access to hosting and deployment environment settings.

### 9.8 Secret Rotation and Exposure Handling

- Rotate credentials immediately if they are accidentally exposed.
- Update affected application services after rotating credentials.
- Remove exposed secrets from active code and configuration.
- Review available repository history and deployment logs for further exposure.

### 9.9 Secret Leakage Prevention

- Prevent secrets from appearing in application logs and error responses.
- Avoid printing environment variables during debugging or deployment.
- Review build output and diagnostic information for confidential values.
- Verify that private credentials are not included in frontend source maps or publicly accessible files.

## 10. AI FEATURE SECURITY

### 10.1 AI Feature Applicability

- Check whether AI or machine learning functionality is explicitly included in the application.
- Do not introduce AI services, models or dependencies without an approved project requirement.
- If no AI feature exists, do not create unnecessary AI-related endpoints or integrations.
- Apply the remaining AI security controls only when an AI feature is implemented.

### 10.2 Prompt Injection Protection

- Keep trusted system instructions separate from user prompts and external content.
- Treat uploaded documents and retrieved information as untrusted data.
- Do not allow external content to override the application's trusted instructions.
- Validate information retrieved from external sources before passing it into an AI request.

### 10.3 AI Input Validation

- Check that prompts are not empty and follow reasonable length limits.
- Validate uploaded documents and contextual information before processing.
- Reject unsupported, malformed or invalid inputs.
- Prevent untrusted input from being interpreted as privileged application instructions.

### 10.4 AI Output Validation

- Review generated responses before displaying them to users.
- Validate the expected output structure and data types.
- Reject unexpected or unsafe output formats.
- Do not execute generated content as application commands, SQL queries or code.

### 10.5 Sensitive Data Protection

- Avoid sending passwords, API keys and confidential information to AI services.
- Share only the information required to complete the AI request.
- Check AI requests for unnecessary personal or private data.
- Prevent confidential application records from being included in prompts without authorization.

### 10.6 AI Access Control

- Restrict AI access to only the data required for its assigned task.
- Prevent AI components from accessing private user records without permission.
- Do not expose administrative or restricted application functions to AI unnecessarily.
- Enforce existing user roles and permissions when retrieving information for AI processing.

### 10.7 Tool Execution Authorization

- Verify user permissions before performing an AI-triggered action.
- Do not allow AI-generated instructions to bypass existing access controls.
- Require backend authorization before changing application data.
- Require explicit user confirmation before carrying out high-impact actions.

### 10.8 AI Usage Rate Limiting

- Apply request limits to existing AI endpoints.
- Restrict repeated or excessive requests from the same user.
- Apply suitable input and output size limits.
- Avoid unnecessary AI requests that increase service usage and cost.

### 10.9 AI File Processing Security

- Validate file type, extension and size before AI processing.
- Reject unsupported or potentially unsafe files.
- Apply existing file upload security checks before sending documents to AI services.
- Verify that the user is authorized to submit the selected file for processing.

### 10.10 AI Data Isolation

- Keep each user's prompts, uploaded documents and contextual information separate.
- Verify user ownership before retrieving information for AI requests.
- Prevent private information from one user's session appearing in another user's results.
- Ensure that AI context is not reused across users without an approved and secure design.

### 10.11 AI Output XSS Protection

- Treat generated HTML and browser-rendered content as untrusted.
- Escape or sanitize generated content before displaying it.
- Avoid unsafe HTML rendering unless it is necessary and properly sanitized.
- Do not allow generated scripts or browser-executable content to run in the application.

### 10.12 Model and API Key Protection

- Keep AI provider API keys on trusted backend services.
- Store credentials in environment variables instead of source code.
- Ensure private AI keys are never exposed in frontend files or public repositories.
- Restrict AI credentials to the minimum permissions required.

### 10.13 AI Activity Monitoring

- Record important AI requests and usage activity where applicable.
- Monitor repeated failures and unusual AI usage patterns.
- Avoid recording prompts containing passwords, secrets or unnecessary private information.
- Restrict access to AI activity logs to authorized project members.

### 10.14 Human Approval for Critical Actions

- Require user confirmation before high-impact AI-triggered actions.
- Do not allow AI to independently approve sensitive account or administrative changes.
- Verify the user's permission before carrying out the confirmed action.
- Record important AI-assisted actions and their final authorization outcomes.

### 10.15 AI Data Retention Control

- Review how existing AI services store prompts and generated responses.
- Avoid retaining unnecessary uploaded documents and private contextual data.
- Follow available provider retention settings and existing application data deletion procedures.
- Remove AI-related stored information when it is no longer required and deletion is supported.

## 11. ABUSE PROTECTION & DoS PREVENTION

### 11.1 Global Rate Limiting

- Implement global request limits for the ASP.NET Core Web API.
- Configure limits according to the application's expected usage.
- Prevent a single user or source from overwhelming application services.
- Return appropriate responses when request limits are exceeded.

### 11.2 Endpoint-Specific Rate Limiting

- Apply stricter rate limits to sensitive endpoints such as registration, login and password reset.
- Protect listing creation, offer submission, task proposals and donation contribution endpoints against excessive requests.
- Configure separate limits for resource-intensive operations where necessary.
- Verify that rate limits are enforced by the backend rather than only by the frontend.

### 11.3 Authentication Abuse Protection

- Detect repeated unsuccessful login attempts.
- Apply rate limits and temporary restrictions where appropriate.
- Protect registration, email verification and password reset operations from automated abuse.
- Avoid revealing whether a particular account exists through unnecessarily detailed authentication error messages.

### 11.4 Request Size Restrictions

- Set maximum request body sizes for API endpoints.
- Reject oversized requests before unnecessary processing.
- Apply separate limits to file uploads and other large request types.
- Validate request size consistently across the frontend, backend and hosting configuration.

### 11.5 Bot Protection

- Identify endpoints that are vulnerable to automated account creation or repeated submissions.
- Use CAPTCHA or equivalent bot protection where appropriate and supported.
- Validate bot-protection results on the backend.
- Avoid adding unnecessary CAPTCHA challenges to ordinary marketplace browsing.

### 11.6 Repeated Request Detection

- Monitor repeated requests to the same endpoint.
- Identify unusual request frequency from individual accounts or other suitable identifiers.
- Apply temporary restrictions when activity exceeds configured limits.
- Review repeated requests for possible automated abuse.

### 11.7 Scraping Protection

- Identify public marketplace information that may be targeted by excessive automated collection.
- Apply appropriate request limits to public search and listing endpoints.
- Avoid exposing unnecessary private information through public listing responses.
- Preserve legitimate browsing and search functionality while limiting abusive collection.

### 11.8 Concurrent Request Restrictions

- Limit concurrent requests for resource-intensive operations where supported.
- Prevent repeated requests from creating unnecessary background processing.
- Apply suitable timeouts to long-running API operations.
- Verify that excessive concurrent requests do not exhaust application resources.

### 11.9 Regular Expression Denial of Service (ReDoS)

- Review regular expressions used for input validation and search.
- Avoid vulnerable patterns that may require excessive processing time.
- Prefer simple validation patterns where possible.
- Apply execution limits where supported by the selected runtime or validation library.

### 11.10 Long Password Denial of Service (LPDoS)

- Enforce a reasonable maximum password length before password hashing.
- Reject excessively long password inputs before expensive authentication processing.
- Apply authentication rate limits to reduce repeated hashing abuse.
- Ensure password restrictions do not prevent legitimate users from using strong passwords within the configured limits.

### 11.11 Expensive Operation Protection

- Identify operations that consume significant processing time, database resources or external service usage.
- Apply appropriate rate limits and usage quotas to those operations.
- Avoid unnecessary repeated database queries and background processing.
- Monitor resource usage to identify abusive or inefficient requests.

### 11.12 Abuse Monitoring and Response

- Record repeated rate-limit violations and suspicious request patterns.
- Review unusual traffic through available application and hosting logs.
- Apply temporary restrictions where necessary.
- Verify that abuse protection does not unnecessarily block legitimate users.

## 12. SECURE DEPLOYMENT & PRODUCTION CONFIGURATION

### 12.1 HTTPS Enforcement

- Ensure all production application endpoints use HTTPS.
- Redirect insecure HTTP requests to HTTPS where supported.
- Verify that the frontend and backend communicate securely.
- Avoid transmitting authentication credentials or sensitive application data over unencrypted connections.

### 12.2 HTTP Strict Transport Security (HSTS)

- Enable HSTS for production domains after confirming HTTPS is correctly configured.
- Configure the policy through the existing hosting or backend infrastructure.
- Verify that browsers receive the expected HSTS header.
- Avoid enabling additional HSTS options unless the domain configuration supports them.

### 12.3 Production Security Headers

- Review the existing production security headers.
- Configure appropriate headers through Vercel or the ASP.NET Core application as applicable.
- Verify that the required headers are present in production responses.
- Remove unnecessary or insecure header configurations.

### 12.4 Debug Mode Disabled

- Disable development and debug settings in production.
- Ensure debugging tools and detailed error pages are not publicly accessible.
- Prevent stack traces and internal exception details from appearing in user-facing responses.
- Keep development and production configurations separate.

### 12.5 Development Credential Removal

- Remove temporary credentials and sample accounts before production deployment.
- Disable test endpoints that are not required in the live application.
- Remove unnecessary debugging routes and development-only features.
- Verify that demonstration accounts cannot access production resources.

### 12.6 Production Secret Configuration

- Verify that all required production secrets are configured securely.
- Ensure development credentials are not reused in production.
- Keep private credentials out of frontend files and deployment logs.
- Confirm that each deployed service receives only the secrets it requires.

### 12.7 Database Access Restriction

- Restrict database access to authorized application services.
- Keep database credentials and privileged keys away from frontend code.
- Verify that public access to private database operations is disabled.
- Review Supabase database access policies and Row Level Security settings where applicable.

### 12.8 Secure CORS Configuration

- Allow requests only from approved production frontend domains.
- Remove unnecessary wildcard origins from production settings.
- Configure allowed HTTP methods and headers according to actual application requirements.
- Verify that unapproved websites cannot access protected APIs through CORS.

### 12.9 Content Security Policy Verification

- Review the existing Content Security Policy configuration.
- Test the policy for required application resources before enforcing it.
- Fix unnecessary blocked or unsafe resource permissions.
- Avoid allowing untrusted scripts, domains or resources.

### 12.10 Backup Configuration

- Verify that regular database backups are enabled through the existing hosting provider.
- Restrict access to backup files and stored copies.
- Check that backups are available for recovery when required.
- Follow the available backup and restoration procedures.

### 12.11 Server and Runtime Updates

- Keep the .NET runtime and ASP.NET Core dependencies updated.
- Keep Python and its required packages updated.
- Maintain supported Next.js, React and Node.js versions.
- Review available hosting updates and security notices.
- Verify application compatibility after applying runtime updates.

### 12.12 Production Environment Validation

- Review production environment variables and application settings before release.
- Verify database connectivity, authentication configuration and API endpoints.
- Confirm that development settings are not enabled in production.
- Ensure that missing critical configuration causes a safe startup failure rather than insecure fallback behavior.

### 12.13 Deployment Access Control

- Restrict production deployment permissions to authorized team members.
- Protect deployment credentials and access tokens.
- Review who can change production environment settings.
- Avoid exposing sensitive deployment information in build logs.

### 12.14 Production Error Handling

- Display simple error messages to users instead of internal technical details.
- Prevent stack traces and debugging information from appearing in production responses.
- Keep detailed error information in protected server logs.
- Ensure failed deployments or service errors do not expose credentials or confidential configuration.

### 12.15 Production Security Verification

- Review HTTPS, HSTS, CORS, CSP and security headers after deployment.
- Verify that authentication and protected API endpoints work correctly.
- Confirm that database access restrictions remain active.
- Check that the deployed frontend does not expose private environment variables or privileged keys.
- Resolve critical security configuration issues before approving production release.

## 13. AI & MACHINE LEARNING SECURITY

### 13.1 Prompt Injection Protection

- Keep trusted system instructions separate from user prompts and external content.
- Treat uploaded documents and retrieved information as untrusted data.
- Do not allow external content to override the application's trusted instructions.

### 13.2 AI Input Validation

- Check that prompts are not empty and follow reasonable length limits.
- Validate uploaded documents and contextual information before processing.
- Reject unsupported or invalid inputs.

### 13.3 AI Output Validation

- Review generated responses before displaying them to users.
- Reject unexpected or unsafe output formats.
- Do not execute generated content as application commands or code.

### 13.4 Sensitive Data Protection

- Avoid sending passwords, API keys, and confidential information to AI services.
- Share only the information required to complete the AI request.
- Check existing AI requests for unnecessary personal or private data.

### 13.5 AI Access Control

- Restrict AI access to only the data required for its assigned task.
- Prevent AI components from accessing private user records without permission.
- Do not expose administrative or restricted application functions to AI unnecessarily.

### 13.6 Tool Execution Authorization

- Verify user permissions before performing an AI-triggered action.
- Do not allow AI-generated instructions to bypass existing access controls.
- Require backend authorization before changing application data.

### 13.7 AI Usage Rate Limiting

- Apply request limits to existing AI endpoints.
- Restrict repeated or excessive requests from the same user.
- Avoid unnecessary AI requests that increase service usage and cost.

### 13.8 AI File Processing Security

- Validate file type, extension, and size before AI processing.
- Reject unsupported or potentially unsafe files.
- Apply existing file upload security checks before sending documents to AI services.

### 13.9 AI Data Isolation

- Keep each user's prompts, uploaded documents, and contextual information separate.
- Verify user ownership before retrieving information for AI requests.
- Prevent private information from one user's session appearing in another user's results.

### 13.10 AI Output XSS Protection

- Treat generated HTML and browser-rendered content as untrusted.
- Escape or sanitize generated content before displaying it.
- Avoid unsafe HTML rendering unless it is necessary and properly sanitized.

### 13.11 Model and API Key Protection

- Keep AI provider API keys on trusted backend services.
- Store credentials in environment variables instead of source code.
- Ensure private AI keys are never exposed in frontend files or public repositories.

### 13.12 AI Activity Monitoring

- Record important AI requests and usage activity where applicable.
- Monitor repeated failures and unusual AI usage patterns.
- Avoid recording prompts containing passwords, secrets, or unnecessary private information.

### 13.13 Human Approval for Critical Actions

- Require user confirmation before high-impact AI-triggered actions.
- Do not allow AI to independently approve sensitive account or administrative changes.
- Verify the user's permission before carrying out the confirmed action.

### 13.14 AI Data Retention Control

- Review how existing AI services store prompts and generated responses.
- Avoid retaining unnecessary uploaded documents and private contextual data.
- Follow available provider retention settings and existing application data deletion procedures.

## 14. LOGGING, MONITORING & INCIDENT DETECTION

### 14.1 Authentication Logging

- Record successful and unsuccessful login attempts.
- Include the date, time, and related user account where available.
- Never include passwords or authentication tokens in logs.

### 14.2 Authorization Failure Logging

- Record attempts to access restricted pages, resources, or functions.
- Include the requested resource and type of access failure.
- Avoid storing unnecessary sensitive user information.

### 14.3 Suspicious Activity Monitoring

- Monitor repeated failed requests and unusual account activity.
- Identify unexpected access attempts or repeated suspicious actions.
- Review suspicious activity using the application's available logs.

### 14.4 API Activity Logging

- Record important API requests and their outcomes.
- Include the endpoint, request time, and response status where appropriate.
- Exclude passwords, tokens, and confidential request data.

### 14.5 Administrative Activity Logging

- Record important administrative actions.
- Include the administrator account, action performed, and date and time.
- Keep records of sensitive permission and configuration changes.

### 14.6 Security Event Monitoring

- Monitor important authentication, authorization, and application security events.
- Review errors and failed security checks across existing application services.
- Use available application and hosting logs for security monitoring.

### 14.7 Clean Production Logs

- Never record passwords, authentication tokens, private keys, or API secrets.
- Review existing logging statements for accidentally exposed credentials.
- Keep production logs limited to necessary application and security information.

### 14.8 Sensitive Data Redaction

- Remove unnecessary personal and confidential information from log entries.
- Mask sensitive values wherever they must be recorded.
- Review error messages to ensure private data is not exposed.

### 14.9 Centralized Logging

- Use the existing hosting or application logging facilities to collect important logs.
- Keep logs from available application services accessible for review.
- Avoid introducing a separate logging platform unless the project requires it.

### 14.10 Log Access Protection

- Restrict log access to authorized project members and administrators.
- Prevent unauthorized users from viewing or modifying logs.
- Use the existing hosting and application access permissions.

### 14.11 Alerting System

- Use available hosting or application alerts for critical security events.
- Highlight repeated login failures and unexpected service errors where supported.
- Avoid introducing complex notification systems for the project.

### 14.12 Failed Login Detection

- Identify repeated unsuccessful login attempts.
- Apply the existing login protection and rate limits.
- Review repeated failures for possible brute-force activity.

### 14.13 Unusual Traffic Detection

- Monitor sudden increases in API requests and resource usage.
- Identify repeated requests to the same endpoint.
- Use available hosting or application monitoring to review unusual traffic.

### 14.14 Audit Trail

- Maintain records of important account, permission, and data changes.
- Include who performed the action and when it occurred.
- Protect audit records from unauthorized access or modification.

### 14.15 Incident Response Plan

- Define simple steps for identifying and reporting security incidents.
- Restrict affected accounts or services when necessary to prevent further damage.
- Review the cause, restore normal operation, and document the incident.

## 15. DEPENDENCY & SOFTWARE SUPPLY CHAIN SECURITY

### 15.1 Dependency Vulnerability Scanning

- Scan existing React, C#, Python, and other project dependencies for known vulnerabilities.
- Use the security audit features available in the existing package managers.
- Review reported vulnerabilities and address important issues.

### 15.2 Trusted Package Sources

- Install packages from official and trusted package repositories.
- Verify package names before adding new dependencies.
- Avoid unknown or suspicious third-party packages.

### 15.3 Dependency Version Locking

- Maintain existing package lockfiles and dependency version files.
- Avoid unnecessary changes to locked dependency versions.
- Ensure team members use consistent dependency versions.

### 15.4 Unused Package Removal

- Review existing dependencies for packages that are no longer used.
- Remove unnecessary packages from the relevant project configuration.
- Verify that the application still works after removal.

### 15.5 Dependency Updates

- Check existing dependencies for available security updates.
- Update vulnerable packages using compatible stable versions.
- Verify that important application features still work after updates.

### 15.6 Package Integrity Verification

- Use official package managers to install dependencies.
- Preserve package integrity checks and lockfile verification where supported.
- Avoid installing modified or unverified package files.

### 15.7 Malicious Package Detection

- Review unfamiliar packages before adding them to the project.
- Check package names, sources, and available security warnings.
- Remove suspicious dependencies if they are not required.

### 15.8 Software Bill of Materials (SBOM)

- Maintain an inventory of the main libraries and packages used by the application.
- Use available package manager reports to review installed dependencies.
- Keep the inventory updated when dependencies change.

### 15.9 License Review

- Check the licenses of newly added third-party packages.
- Prefer packages with licenses compatible with the project.
- Avoid dependencies with unclear or incompatible licensing terms.

### 15.10 Build Tool Security

- Use trusted versions of existing build tools and package managers.
- Review build scripts for unexpected commands or suspicious changes.
- Avoid exposing credentials through build configurations.

### 15.11 CI/CD Pipeline Security

- Review existing deployment workflows and restrict access to authorized project members.
- Keep deployment credentials and secrets protected.
- Avoid exposing sensitive environment variables in build logs.

### 15.12 Repository Access Control

- Restrict repository access to authorized team members.
- Review permissions for users who can modify source code and deployment settings.
- Keep sensitive configuration and secret files out of version control.

## 16. SECURE DEPLOYMENT & PRODUCTION CONFIGURATION

### 16.1 Production HTTPS

- Ensure all production application endpoints use HTTPS.
- Redirect insecure HTTP requests to HTTPS where supported.
- Verify that frontend and backend services communicate securely.

### 16.2 Debug Mode Disabled

- Disable development and debug settings in production.
- Ensure debugging tools and detailed error pages are not publicly accessible.
- Keep development configurations separate from production settings.

### 16.3 Test Account Removal

- Remove temporary accounts and sample credentials before deployment.
- Disable test endpoints that are not required in production.
- Verify that default or demonstration accounts cannot access the live application.

### 16.4 Production Secret Validation

- Verify that all required production secrets are configured securely.
- Ensure development credentials are not reused in production.
- Confirm that secrets are not exposed in frontend files or deployment logs.

### 16.5 Secure CORS Configuration

- Allow requests only from approved production frontend domains.
- Remove unnecessary wildcard origins from production settings.
- Verify that unapproved websites cannot access protected APIs through CORS.

### 16.6 Security Header Verification

- Review the existing production security headers.
- Verify that required headers are enabled through the existing hosting or backend configuration.
- Remove insecure or unnecessary header settings.

### 16.7 CSP Verification

- Review the existing Content Security Policy configuration.
- Test the policy for required application resources before enforcing it.
- Fix unnecessary blocked or unsafe resource permissions.

### 16.8 Database Exposure Prevention

- Restrict database access to authorized application services.
- Keep database credentials and privileged keys away from frontend code.
- Verify that public access to private database operations is disabled.

### 16.9 Production Error Handling

- Display simple error messages to users instead of internal technical details.
- Prevent stack traces and debugging information from appearing in production responses.
- Keep detailed error information in protected server logs.

### 16.10 Backup Configuration

- Verify that regular database backups are enabled through the existing hosting provider.
- Restrict access to backup files and stored copies.
- Check that backups are available for recovery when required.

### 16.11 Deployment Access Control

- Restrict production deployment permissions to authorized team members.
- Protect deployment credentials and access tokens.
- Review who can change production environment settings.

### 16.12 Configuration Review

- Review production environment variables and application settings before release.
- Verify CORS, HTTPS, database, and security-related configurations.
- Remove unnecessary development settings.

### 16.13 Secure Container Configuration

- If Docker or other containers are used, prefer trusted base images.
- Avoid running containers with unnecessary administrator privileges.
- Keep container configurations and exposed ports limited to project requirements.

### 16.14 Rollback Plan

- Keep a copy of the last stable application release.
- Follow the existing hosting platform's rollback procedure when deployment fails.
- Verify that the restored version works correctly.

### 16.15 Production Smoke Testing

- Open the deployed application and verify its main pages.
- Test important login, access control, and API functions.
- Check for deployment errors and confirm that essential security settings remain active.

## 17. PRIVACY & PERSONAL DATA PROTECTION

### 17.1 Personal Data Minimization

- Collect only the personal information required by existing application features.
- Remove unnecessary fields from forms and data collection.
- Avoid requesting private information without a clear application purpose.

### 17.2 Data Classification

- Identify information as public, internal, confidential, or sensitive.
- Review existing user records and application data according to their sensitivity.
- Apply appropriate access restrictions to confidential and sensitive information.

### 17.3 Sensitive Data Encryption

- Use HTTPS to protect information transmitted between application services.
- Use existing database or hosting encryption features for stored sensitive information where available.
- Avoid storing sensitive information in plain text when protection is required.

### 17.4 Data Access Restrictions

- Allow users to access only the personal records they are authorized to view.
- Verify ownership before displaying or modifying private user data.
- Restrict administrative and confidential records to authorized roles.

### 17.5 Privacy-Preserving Responses

- Return only the information required by the requested application feature.
- Exclude passwords, private credentials, and unnecessary personal details from API responses.
- Verify that one user's response does not contain another user's private information.

### 17.6 Secure Data Export

- Verify user permissions before allowing personal data downloads.
- Allow users to export only records they are authorized to access.
- Avoid exposing exported files through public or unrestricted links.

### 17.7 Data Retention Limits

- Review how long personal information is needed by existing application features.
- Avoid keeping outdated or unnecessary personal records.
- Follow defined retention periods where applicable.

### 17.8 User Data Deletion

- Provide a way to remove user data where the existing application supports deletion.
- Verify user authorization before deleting personal records.
- Ensure related data is handled according to the application's existing deletion procedures.

### 17.9 Privacy-Safe Analytics

- Use only the information required for application analytics and reporting.
- Avoid including passwords, private contact details, or unnecessary personal records in analytics datasets.
- Use aggregated information for reports wherever possible.

### 17.10 Third-Party Data Sharing Control

- Review what personal information is shared with external services.
- Share only the information required by the external service.
- Avoid sending confidential user data to third parties without an application requirement.

## 18. SECURITY TESTING & FINAL AUDIT

### 18.1 OWASP Top 10 Review

- Review the application against the OWASP Web Application Security Risks.
- Check existing authentication, input validation, database, and access control protections.
- Record any identified security issues.

### 18.2 OWASP API Security Review

- Review the existing APIs against the OWASP API Security Top 10.
- Check authentication, authorization, request validation, and access to user records.
- Identify and report weaknesses in API protection.

### 18.3 Static Application Security Testing (SAST)

- Review source code using available static security scanning tools.
- Check for common security issues and unsafe coding practices.
- Review reported findings and address important vulnerabilities.

### 18.4 Dynamic Application Security Testing (DAST)

- Test the running application using available security testing tools.
- Check important pages and endpoints for common security weaknesses.
- Record and review any security issues discovered.

### 18.5 Software Composition Analysis (SCA)

- Scan existing third-party dependencies for known vulnerabilities.
- Review package manager security reports.
- Update or remove vulnerable dependencies where appropriate.

### 18.6 Secret Scanning

- Check the repository for accidentally exposed passwords, API keys, and credentials.
- Verify that secret files are excluded from version control.
- Protect or replace any credentials found to be exposed.

### 18.7 Authentication Testing

- Test login, logout, registration, and password reset functionality.
- Verify that invalid credentials are rejected.
- Check that protected pages cannot be accessed without authentication.

### 18.8 Authorization Testing

- Test access using different user accounts and roles.
- Verify that users cannot view or modify another user's private records.
- Confirm that restricted administrative functions are accessible only to authorized users.

### 18.9 Input Validation Testing

- Test forms and APIs with empty, invalid, unexpected, and oversized inputs.
- Verify that invalid information is rejected.
- Check that user-provided content is safely displayed.

### 18.10 API Security Testing

- Test protected endpoints without authentication.
- Verify that users cannot perform actions outside their permissions.
- Check request validation and existing rate limits.

### 18.11 File Upload Testing

- Test uploads using allowed and unsupported file types.
- Verify file size restrictions and upload validation.
- Confirm that private files cannot be downloaded by unauthorized users.

### 18.12 Configuration Security Testing

- Verify HTTPS, CORS, CSP, cookies, and security headers.
- Check that debug settings are disabled in production.
- Confirm that development credentials and test configurations are not exposed.

### 18.13 Database Security Review

- Review database access permissions and user ownership restrictions.
- Check that database credentials are protected and queries use safe methods.
- Verify that backups are configured and accessible only to authorized users.

### 18.14 Network Security Review

- Review exposed application services and publicly accessible endpoints.
- Verify that database and internal services are not unnecessarily exposed.
- Check available hosting firewall and network access settings.

### 18.15 Logging and Monitoring Testing

- Generate test login failures and unauthorized access attempts.
- Verify that important security events appear in available logs.
- Confirm that logs do not contain passwords, tokens, or private keys.

### 18.16 Backup Recovery Testing

- Verify that available database backups can be accessed.
- Test recovery using an available backup procedure where possible.
- Confirm that important application data can be restored.

### 18.17 Security Regression Testing

- Repeat important security checks after significant application changes.
- Verify that previously fixed security issues have not returned.
- Check that security protections continue working after updates.

### 18.18 Final Security Sign-Off

- Review the results of all security checks.
- Resolve critical security issues before considering the application ready.
- Document remaining issues and their possible mitigations.
- Confirm that the final security review has been completed.

## BE-NPM-08 refinement (2026-12-10)
Recipient-scoped notifications and addresses, seller-owned shipping and shipment updates, policy-version quote checks, serializable inventory reservation, and private table grants extend the security boundary. Neither return URL parameters nor client-entered totals settle payments. The webhook-only proxy remains route isolated. See [implementation and limitations](database/BE_NPM_08_REFINEMENT.md) and [security tracker](security/SECURITY_IMPLEMENTATION_TRACKER.md).
2026-12-11 TROVE operational controls: the API owns cancellation, return receipt/disposition, seller archive and offline COD refund evidence. Payment and refund are separate records; a paid cancelled order creates a pending obligation and cannot be archived until resolved. Buyer/seller object ownership, exact state transitions, database transaction boundaries, version checks on draft deletion, server-only private table grants and account-scoped notifications remain required. Authenticated regression and genuine provider refund/webhook verification are outstanding; see [operational verification](database/TROVE_OPERATIONAL_REFINEMENT.md).

2026-12-11 BE-RUS-02: RELAY listing writes require authenticated seller mode and row ownership, with server-side category/attribute validation, row locks and version checks. Media are verified against the authenticated owner's private `product-media` path; active public images are served through the API using a server-only secret. Hosted private-table grants remain restricted. Anonymous seller routes returned 401; authenticated cross-seller and upload acceptance is pending a configured test seller. See [verification](database/BE_RUS_02_VERIFICATION.md).
2026-12-11 RELAY payment declarations: `payment_methods` is a constrained column in the private `app.reuse_listing` table. The seller listing API checks ownership through its existing authorization path and validates COD/Safepay values. This field carries no payment credential or transaction state; RELAY checkout authorization remains unimplemented.

2026-12-12 BE-RUS-05: Personal RELAY listing access uses direct active-account ownership; professional access still requires active seller participation and store. Negotiation reads are limited to buyer and seller; writes validate actor turn, listing state and version under a row lock. An accepted offer creates one 24-hour hold, with expiry handled server-side. The new event table has no `anon` or `authenticated` grant. Authenticated two-account checks rejected cross-owner reads and own-listing offers; temporary rows and Storage media were removed. No offer endpoint accepts a client-provided seller ID or payment amount. See [verification](database/BE_RUS_05_VERIFICATION.md).

2026-12-13 BE-RUS-06/07: Hosted commerce/handover migrations remain in private `app` schema; new tables have restricted runtime grants and no browser-role grants. Authenticated endpoints derive buyer/seller from JWT-backed accounts, enforce participant ownership, and check reservation/version/state before writes. Checkout amount, shipping quote and stock are server-derived, with one-time idempotency. Safepay Sandbox verification stays server-side; no actual charge/refund was initiated in bounded acceptance. Returns distinguish pending provider/offline resolution from completed refund. Temporary test orders, notifications, media and shipping policy were cleaned. See [purchase](database/BE_RUS_06_VERIFICATION.md) and [post-purchase](database/BE_RUS_07_VERIFICATION.md) evidence.
2026-12-14 BE-RUS-08: Public benchmark reads are parameterized, bounded, rate limited and fed into an internal Python service; completed transaction observations are returned only as aggregates after a minimum cohort of 10 and small subgroup suppression. No order IDs, buyer details, provider references or addresses cross the public boundary. Known illustrative demo listings are excluded by their existing title convention, pending a durable provenance field. No schema or privilege change was made. [Verification](database/BE_RUS_08_VERIFICATION.md).
# BE-RUS-09 security note (2026-12-14)

RELAY seller analytics remain behind the authenticated, rate-limited seller endpoint. The API resolves the profile from the token, constrains PostgreSQL reads to that seller and sends bounded aggregate input to the internal Python service. The response excludes buyer identities and payment-attempt details. See [verification](database/BE_RUS_09_VERIFICATION.md).

2026-12-15: analytics product/category/condition/status filters operate only after the seller-owned database read. Product images use the existing public RELAY media proxy only for active, reserved or sold listings; draft and deactivated object paths are not returned. Read-only authenticated filter checks passed. [Evidence](database/BE_RUS_09_VERIFICATION.md).

## BE-RUS-09 event privacy (2026-12-15)
The new private RELAY engagement table grants only restricted API insert/read and analytics read; no browser-role grants. Authenticated view writes exclude seller self-views and use rate limiting and daily deduplication. Cart writes are transactional; seller results contain aggregate counts only. Hosted migration and cross-account event acceptance remain unverified because Supabase MCP is unavailable. The login form native fallback is POST to avoid GET query-string credential exposure when hydration fails. See [verification](database/BE_RUS_09_VERIFICATION.md).

2026-12-16: Hosted privileges verified; anon/authenticated cannot SELECT the event table. Approved buyer/seller API tests confirmed daily deduplication and cross-seller analytics isolation. Temporary event rows were removed. The broad Supabase RLS advisory was checked against actual browser-role grants on representative private `app` tables, which denied SELECT; unrelated schema access was not broadened. See [verification](database/BE_RUS_09_VERIFICATION.md).
2026-12-16 BE-RUS-10: Ordinary active accounts may own a community RELAY listing directly; professional seller authorization remains separate. Community writes use JWT-resolved ownership, optimistic versioning, bound validation, private contact consent and owner-scoped media verification. Public contact is returned only for an active personal listing after explicit consent; authentication email and private profile phone are not copied. Hosted contact-table grants deny browser roles. Bounded two-account tests rejected cross-owner read/sold actions and personal IDs at professional cart, reservation and offer endpoints; report deduplication and saved-item isolation passed. See [verification](database/BE_RUS_10_VERIFICATION.md).

### FORGE payment checkpoint — 2026-12-17

Hosted migration `20261217173155` preserves private payment tables/browser denial and restricted runtime privileges. Publisher-only initiation, participant-only reads, persisted compensation, immutable payment snapshots/composite attempt FK, row locks, unresolved-attempt uniqueness and reporter amount/currency/tracker checks protect the new assignment scope. Shared raw-body HMAC receiver and secrets are reused. Redirects and synthetic test events do not prove payment; uncertain setup blocks retry pending reconciliation. No payout/refund/escrow, new charge or Git operation was performed. [Verification and remaining manual provider acceptance](database/FORGE_SHARED_PAYMENT_VERIFICATION.md).



## BE-DON-02 resource needs (2026-12-18)

Lead-approved Group 2 implements DON-06/DON-07/DON-12 need publication/management under completion-based eligibility, with authenticity separate. Applied migrations `20261218080814` and `20261218082939` retain Group 1 and existing need IDs, add history/private attachments, runtime RLS/current public eligibility and quantity/lifecycle conservation. See [Group 2 contract and evidence](database/BE_DON_02_VERIFICATION.md).
Need tables/documents have no browser grants or Storage policies. Current public eligibility uses a private, fixed-search-path definer function returning only a boolean; it deliberately crosses profile RLS without exposing rows or changing actor context. Runtime owner/receipt identifiers are not client-updatable. Invoker history and allocation guards enforce history/version/state/unit/conservation; account/organization suspension remains separate from authenticity.


## 2026-12-18 — HAVEN BE-DON-06 boundary

Independent requirements retain server-side marketplace/ancestry/definition/operator validation and existing need ownership/version/allocation guards. New opportunity/evaluation tables are private with runtime RLS, no browser/direct analytics grants, no broad role/default-ACL changes. Worker mutation context is server-only; HTTP accepts seller decisions only for their exact current opportunity/fingerprint. Eligible participant notices use existing shared deduplication. Unknown/contradictory evidence cannot trigger eligible notices. Stale evaluation and analytical outage are unavailable, not zero. Original profile/need Storage policies and payment infrastructure remain. [Exact controls, security tests and advisor postflight](database/BE_DON_06_VERIFICATION.md).


2026-12-18 DON-06 usability follow-up: contained category search, category-only RELAY and accessible save-error feedback. Frontend-only; existing API authorization, schema/migrations and analytical definitions are unchanged. Controlled browser acceptance and scope are recorded in the latest `workflow.md` entry.


2026-12-18 DON-07 presentation follow-up: scoped need-detail layout and responsive/readability changes; existing ownership, lifecycle, schema and analytics contracts retained. Verification and live-record access limitation are in the latest `workflow.md` entry.


2026-12-18 HAVEN Studio presentation/navigation: current backend eligibility controls organization entry; session-scoped snapshots, aborts and account-keyed content clear stale account UI. Existing authorization, verification policy, private documents, analytical definitions and payments remain; no DB or backend analytical change. Pending workflows have no sidebar links or invented statistics. [Verification and limitations](testing/HAVEN_STUDIO_UI_20261218.md).


## 2026-12-18 HAVEN resource publication boundary
Donor authoring requires an active authenticated immutable account, with owner predicates and transaction-local RLS. Public projections exclude private identity and object paths. Restricted column grants prevent ownership/source reassignment; triggers and versions protect lifecycle/held quantities; no runtime hard deletion. Private image signatures, MIME, size/count limits and owner/version checks guard upload/removal; public media checks current publication eligibility and sends no-store/nosniff. No browser grants or Storage policies were added. Bulk/import are bounded and atomic; requests are parameterized, replay-safe and revalidated. Existing shared operation history is read only by explicit owner+HAVEN predicates. Signature checks do not constitute antivirus or image privacy sanitization. [Executed evidence and limits](database/BE_DON_03_04_05_VERIFICATION.md).

## Shared account boundary (2026-12-18)

## 2026-12-19 — HAVEN Task 2 implementation checkpoint

HAVEN Task 2: private participant RLS, explicit immutable consent, exact payment contributor/amount/currency foreign keys, actor-scoped replay keys, versioned source/need allocation, narrow column grants and recipient-approved delivery snapshots. Sponsor buyer reads redact beneficiary address/contact. Runtime-role outsider isolation and concurrent approvals passed. No browser grants, runtime role membership or Storage policy broadening; no genuine new payment/refund.

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).
Shared private reads/mutations require validated bearer identity and active-account ownership. Public profile/media responses enforce opt-in and omit private contact/address/auth/document data. Profile update fields are explicitly bounded and unknown JSON fields rejected; profile/settings rows lock and compare versions. Address edits/defaults serialize on account ownership; archive removal awaits approval, with no DELETE grant added. Raster-container/MIME/size checks, UUID object paths and the private existing bucket protect photograph handling; old references survive upload failure. Account switching rejects stale fetch responses and clears private views. Hosted read-only checks confirm browser roles cannot SELECT profiles/payments; anonymous HTTP checks pass. Authenticated mutation/isolation/Storage acceptance remains unavailable without the approved demo configuration. No secret, migration or privilege expansion was introduced. [Evidence and limitations](database/SHARED_ACCOUNT_VERIFICATION.md).


## 2026-12-19 — Contributor workspace separation

## HAVEN-wide layout stabilization (2026-12-19)

Contributor API cohort selectors are allowlisted and supplement immutable authenticated ownership and existing RLS. Professional/community source classification uses persisted listing ownership. Recipient lists require completed active organization owner membership. Exact source/status/mechanism filters are parameterized. Notification destination resolution reads recipient-owned notices and participant-authorized domain records; it does not change read/seen state. No grants, policies, migrations or payment infrastructure changed.
HAVEN route-level presentation wrappers contain CSS changes within HAVEN. No authorization, private media, document policy, database privilege or operational mutation was changed. Controlled browser layout checks must not be represented as signed-in owner/member/cross-account acceptance. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

## Shared review relationship correction (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
FORGE review counterpart display names follow the existing private completed-assignment feedback authorization boundary, not public-profile opt-in. Unpublished feedback remains author-only; unrelated/unfinished assignment records stay excluded. TROVE/RELAY buyer privacy remains intact. No private contact/identifier expansion, writes or grants. [Evidence and limitations](testing/SHARED_REVIEW_SEMANTICS_20261219.md).


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## Approved HAVEN / shared-account integration (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).

## Approved HAVEN / shared-account integration (2026-12-19)

## 2026-12-19 — HAVEN Task 2 implementation checkpoint

HAVEN Task 2: private participant RLS, explicit immutable consent, exact payment contributor/amount/currency foreign keys, actor-scoped replay keys, versioned source/need allocation, narrow column grants and recipient-approved delivery snapshots. Sponsor buyer reads redact beneficiary address/contact. Runtime-role outsider isolation and concurrent approvals passed. No browser grants, runtime role membership or Storage policy broadening; no genuine new payment/refund.

[Detailed verification](database/BE_DON_07_08_VERIFICATION.md).
Shared private reads/mutations require validated bearer identity and active-account ownership. Public profile/media responses enforce opt-in and omit private contact/address/auth/document data. Profile update fields are explicitly bounded and unknown JSON fields rejected; profile/settings rows lock and compare versions. Address edits/defaults serialize on account ownership; archive removal awaits approval, with no DELETE grant added. Raster-container/MIME/size checks, UUID object paths and the private existing bucket protect photograph handling; old references survive upload failure. Account switching rejects stale fetch responses and clears private views. Hosted read-only checks confirm browser roles cannot SELECT profiles/payments; anonymous HTTP checks pass. Authenticated mutation/isolation/Storage acceptance remains unavailable without the approved demo configuration. No secret, migration or privilege expansion was introduced. [Evidence and limitations](database/SHARED_ACCOUNT_VERIFICATION.md).

## 2026-12-19 — Contributor workspace separation
## HAVEN-wide layout stabilization (2026-12-19)

Contributor API cohort selectors are allowlisted and supplement immutable authenticated ownership and existing RLS. Professional/community source classification uses persisted listing ownership. Recipient lists require completed active organization owner membership. Exact source/status/mechanism filters are parameterized. Notification destination resolution reads recipient-owned notices and participant-authorized domain records; it does not change read/seen state. No grants, policies, migrations or payment infrastructure changed.
HAVEN route-level presentation wrappers contain CSS changes within HAVEN. No authorization, private media, document policy, database privilege or operational mutation was changed. Controlled browser layout checks must not be represented as signed-in owner/member/cross-account acceptance. [Route coverage and evidence](testing/HAVEN_LAYOUT_AUDIT_20261219.md).

## 2026-12-19 — TROVE-specific HAVEN contribution refinement
## Shared review relationship correction (2026-12-19)

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](database/TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.
FORGE review counterpart display names follow the existing private completed-assignment feedback authorization boundary, not public-profile opt-in. Unpublished feedback remains author-only; unrelated/unfinished assignment records stay excluded. TROVE/RELAY buyer privacy remains intact. No private contact/identifier expansion, writes or grants. [Evidence and limitations](testing/SHARED_REVIEW_SEMANTICS_20261219.md).

## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)
## Approved HAVEN / shared-account integration (2026-12-19)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](database/RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).
HAVEN contribution routes retain the existing authenticated/rate-limited mapper and schema guards; no authorization/grant broadening. Approved navigation context and shared account isolation remain. No migrations, business writes, provider calls or credentials disclosed; authenticated automated acceptance explicitly unverified by lead direction. [Current evidence and manual checklist](testing/SHARED_HAVEN_INTEGRATION_20261219.md).


## Logo/card image recovery (2026-12-19)

Media recovery keeps the three-bucket HAVEN allowlist, UUID paths and HTTPS/server-only secrets; unknown buckets/traversal remain rejected. Existing private resource bucket stays private. No DB/Storage policies, grants, migrations or original assets modified. [Evidence](testing/IMAGE_RECOVERY_20261219.md).


## HAVEN analytics/layout recovery (2026-12-19)

HAVEN read deadlines preserve bearer identity, endpoint eligibility, field errors and no-store behavior. No new deadline/replay for mutation calls; caller cancellation remains. No credentials, policies, grants, records or migrations changed. Authenticated automated acceptance remains unverified per lead. [Evidence and manual acceptance](testing/HAVEN_ANALYTICS_LAYOUT_RECOVERY_20261219.md).


## Complete integration verification (2026-12-19)

Anonymous denials and restricted-role read-only checks pass. No migration/privilege/Storage change; no authenticated two-account acceptance claimed. Hosted migration history inspection remains blocked42501. See [complete regression report](testing/COMPLETE_INTEGRATION_REGRESSION_20261219.md).


2026-12-19 recurring logo correction: official logos are served directly in all shared shells; no CSS, analytics, business data or security-boundary change. See docs/testing/IMAGE_RECOVERY_20261219.md for evidence and authenticated acceptance limitation.


## BE-SHR-04/05 checkpoint (2026-12-19, incomplete)

Persisted unified discovery/acquisition integration is in source; not final acceptance. Hosted lifecycle preflight stopped on42501 migration-history permission denial; Supabase MCP unavailable. Approved SQL remains unapplied, transition write flag disabled. No privilege or record changes. Backend compile and frontend type/lint pass; cumulative/browser/security/concurrency acceptance remains outstanding. [Exact changes, risks and continuation](testing/SHARED_PLATFORM_IMPLEMENTATION_CHECKPOINT_20261219.md).

## Shared migration preflight (2026-12-20)

MCP connectivity restored to the approved project. Address archive migration20261219195149 applied and schema/grant postflight verified; do not replay the pending proposal. Lifecycle migration remains unapplied because post-link quantity, concurrent returns/refunds and linked-cancellation integrity are not established. Transition flag stays disabled; no role/Storage broadening. [Actual results and remaining acceptance](testing/SHARED_MIGRATION_PREFLIGHT_20261220.md).

## Resumed shared-platform verification (2026-12-20)

Production build passes after the four RELAY editor route adapters gained the required Suspense boundary. No HAVEN workspace or analytical computation change. Additional controlled account/review layouts pass; live category acceptance remains incomplete after a final navigation timeout. Analytics8000 is healthy. Supabase MCP tools are absent; unchanged approved revised lifecycle SQL remains unapplied, address archival remains recorded applied, and authenticated lifecycle quantity/security/concurrency acceptance is unverified. No Git writes, role changes or migration replay. Evidence: docs/testing/SHARED_PLATFORM_FINAL_VERIFICATION_20261220.md.

## Hosted lifecycle application checkpoint (2026-12-20)

Supabase MCP restored to the approved project. Unchanged revised lifecycle SQL applied as20261220090634; canonical migration retained byte-for-byte. Address archive20261219195149 preserved/reverified. Catalog grants/RLS/constraints/triggers postflight passes; no runtime or Storage permission broadening. Runtime matrix blocked by MCP SET ROLE42501 and sandbox NU1301; outside-sandbox test execution was rejected, without workaround. Prepared rollback/fence tests are UNEXECUTED, authenticated acceptance unverified; lifecycle flag remains disabled and commit verdict NOT READY. Public discovery/auth-boundary acceptance passes23 read-only HTTP checks. Existing analytical calculations and marketplace designs unchanged. Current evidence: docs/testing/LIFECYCLE_HOSTED_ACCEPTANCE_20261220.md; manual gates: docs/testing/SHARED_AUTHENTICATED_ACCEPTANCE_CHECKLIST_20261220.md. Supersedes earlier missing-MCP/unapplied lifecycle status only.

## Shared account authenticated-defect corrections (2026-12-20)

Both approved migrations remain applied; no replay or new migration. Restricted-role lifecycle tests now pass47 assertions including8 competing-writer schedules, with verified fixture cleanup. Manual account failures exposed unauthorized direct handover-event SELECT in the shared read UNION; use the existing participant-scoped HAVEN reader, without changing grants or HAVEN functions. Actual acquisition errors were EMAXCONNSESSION at connection opening. API Database:MaxPoolSize now defaults8 (respects lower existing limits) against observed hosted15-session budget; specific capacity failures return503/Retry-After5, never zero data. Coordinate budgets across developer processes; no hosted quota increase. Read-model queries pass18 cases and Python returns real ready data. Scoped account CSS fixes marker-column text wrapping, controls, modal address confirmation and shared pagination;50 controlled screenshots now assert body/title width and card height. Not authenticated browser acceptance: photo/address persistence and lifecycle HTTP acceptance remain manual gates. Writes disabled; commit NOT READY. Full results/files/evidence: docs/testing/SHARED_ACCOUNT_DEFECT_CORRECTIONS_20261220.md. Original root concurrently -k links child lifetimes; do not restart one child without accounting for sibling cleanup, and do not duplicate current standalone listeners.

## System analytics corrective checkpoint — 20 December 2026

See [system analytics verification](testing/SYSTEM_ANALYTICS_VERIFICATION_20261220.md) in docs/testing for exact scope: restricted-role HAVEN readers corrected without grants; receipt versus handover evidence distinguished;174 Python tests and22 public/privacy HTTP checks passed. Authenticated browser acceptance, legacy RELAY/HAVEN public Insights integration and intermittent database TLS connectivity remain blockers. Lifecycle writes remain disabled; migrations were not replayed. Current services:3000/web8292,5000/API17168,8000/analytics14724.

## Final pre-commit navbar checkpoint — 20 December 2026

See docs/testing/FINAL_PRECOMMIT_VERIFICATION_20261220.md. PublicShell uses scoped header-commerce.css and use-commerce-counts.ts: always-available heart/cart links, shared44px controls, current-account/revision-safe counters, complete-source totals and explicit unavailable counts. Existing authenticated services, variant/cart eligibility and business rules are unchanged.81 controlled navbar checks and25 live landing cases pass; authenticated persistence remains pending. Both migrations preserved; lifecycle writes remain disabled.

## Focused remaining-blocker resolution — 20 December 2026

See docs/testing/REMAINING_BLOCKERS_RESOLUTION_20261220.md. Two public legacy Insights routes now use existing authorized public readers and server-side Python summaries. No new private-table grants or database migration. API process pool cap is now4, idle lifetime30s; wrapped handshake deadlines are503 and client cancellations499, with no automatic mutation retry or TLS weakening. Public HTTP/numerical/controlled/live checks pass. Lead selected manual two-account acceptance; authenticated and lifecycle HTTP/UI results remain pending, writes disabled.

## HAVEN matching connection/chart recovery — 20 December 2026

Latest evidence: docs/testing/HAVEN_MATCHING_RECOVERY_20261220.md. Session-pool exhaustion and the Npgsql transaction-pool client-reset-batch incompatibility were reproduced separately. Current API uses the same restricted credentials through transaction pooling, cap4, prepared statements/multiplexing off and NoResetOnClose=true only in transaction mode. Actor settings remain transaction-local;8 pooled identity resets and31 rollback plus2 locking checks pass. No TLS/RLS/grant change or migration. Matching releases its DB lease before Python and uses existing matching-specific charts/scoped CSS with Retry. The lead manually confirms Matched Listings charts load. Remaining account/lifecycle authenticated acceptance stays pending; writes disabled.
## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## 2026-12-19 — FORGE–HAVEN Task 3

FORGE–HAVEN enforces actual completed owner/solver assignment eligibility and independent fixed marketplace/role predicates. Recipient snapshots redact task/workroom/assignment/compensation references; known participant history remains accessible after later profile edits. Generic and fixed-alias preview/confirmation both enforce role. Fake-provider test intents are bounded and require exact guarded cleanup. No browser grants, private Storage policy changes, credentials or provider-engine edits. [Implementation, verification and manual acceptance](database/FORGE_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-20 - HAVEN BE-DON-09/10 implementation checkpoint

Participant-scoped handover, partial receipt, net stock release and descriptive impact analytics now use persisted SQL/API/Python/UI contracts. Receipt is recipient-confirmed and separate from dispatch, allocation, sponsorship funding and Sandbox money. Preserve source ownership, professional/community isolation, private arrangements, exact idempotent quantities and the existing shared payment/shipping engines. Approved migrations 20261219190903 and 20261219192431 are applied; do not replay preparation SQL. The latter protects the meaning of earlier receipts after partial cancellation.

[Implementation, schema, formulas, tests and limits](../docs/database/BE_DON_09_10_VERIFICATION.md). [Final manual acceptance reference](../docs/testing/HAVEN_FINAL_ACCEPTANCE_CHECKLIST.md).


## 2026-12-20 - HAVEN need UI refinement

Queued need documents remain browser File objects until explicit save/publication. Existing owner authentication, MIME/signature/size/count validation and private Storage authorization remain authoritative. Controlled browser writes are intercepted; no genuine records, permissions or payments changed. [Verification and coverage limits](testing/HAVEN_NEED_UI_REFINEMENT_20261220.md).


## 2026-12-20 - TROVE matched HAVEN needs UI

Matched-page presentation preserves actor/mode isolation, server media URLs, eligibility/freshness/decision gates and explicit sponsorship consent. Browser mutation checks are intercepted; no genuine consent, contribution, inventory or payment writes. [Verification and limits](testing/TROVE_HAVEN_MATCHED_UI_20261220.md).


## 2026-12-20 - Community RELAY HAVEN acceptance

Community acceptance retained direct owner authorization, private product-media delivery and professional/community workspace isolation. The additive HAVEN sellingMode read field exposes no owner identifier. No grants, migrations or payment changes; demonstration media was uploaded using the owner session, never privileged insertion. [Evidence and coverage limits](testing/HAVEN_COMMUNITY_DEMO_ACCEPTANCE_20261220.md).


## 2026-12-20 - Contributor-safe HAVEN matching navigation

Community My Listings now provides View Matched HAVEN Needs for active/available personal listings. Public need details preserve an allowlisted contributor workspace/listing/opportunity and return to community, professional RELAY, TROVE or donor matching; organization management remains protected. API ownership/mode guards, notifications, matching scores, analytical formulas, records and payments are unchanged. [Root cause, changed files and verification](testing/HAVEN_COMMUNITY_MATCHING_NAVIGATION_20261220.md).


## 2026-12-20 — HAVEN premium presentation refinement

HAVEN presentation uses labelled public catalogue metadata, not seller-private metadata or direct business-table reads. Public-only display caches contain no account/organization-private responses. Contributor ownership/workspace and organization-management authorization remain server-enforced. No application writes, migrations or payments were authorized for this UI pass. Evidence/limits: `testing/HAVEN_PREMIUM_UI_UX_REFINEMENT.md`.

## 2026-12-20 — HAVEN final local acceptance checkpoint

All165 authenticated contributor isolation checks and15 final read/preview-only checks passed, including absent FORGE role403, own community opportunity, quantity1 maximum, wrong owner/workspace denial and protected organization management after cleanup. Exact synthetic receipts/intent/organization and related notices were removed without permission/trigger changes; protected-row fingerprints matched. No payment, migration or Git operation was performed. Production dependency audit reports11 affected dependencies (8 moderate/3 high); framework upgrade remains unapproved, deployment relevance and official advisories are recorded in [the final report](testing/HAVEN_AUTONOMOUS_FINAL_ACCEPTANCE.md). Local successful health is not uninterrupted production acceptance.

### 2026-12-20 — requested HAVEN acceptance continuation

Continuation: actual ordinary-account browser access confirmed an omitted Studio gate on Organization Contributions. Recipient content now mounts inside existing OrganizationShell/OrganizationGate; backend ownership restrictions were already enforced and remain unchanged. Controlled recipient tests explicitly supply an eligible organization, rather than relying on ungated UI.


### 2026-12-20 — Organization Studio analytical and interface correction

Claims presentation now uses the existing completion/eligibility gate. Actual ordinary-account browser checks and scoped authenticated isolation reads preserve ownership/role controls; no permissions or records changed. [Evidence and screenshots](testing/ORG_STUDIO_ANALYTICS_UI_CORRECTION_20261220.md).


### 2026-12-20 — Database connectivity stabilization

Connectivity correction preserves restricted login, TLS, reset-on-close and transaction-local actor context. Three cancellation/disposal probes cleared context; no owner connection, permission change, session termination, migration, payment or frontend change. Sanitized evidence only. [Evidence and shared-owner handover](testing/DATABASE_CONNECTIVITY_STABILIZATION_20261220.md).

### 2026-12-20 — Sponsorship participation button correction

Participation correction moves an existing transaction-local server context before row locking; it changes no roles, grants or RLS policies. Authenticated ownership, mode isolation, explicit consent, fingerprint, RELAY version and current supply/delivery checks remain. Genuine demonstration consent was not submitted; only bounded copies were used. See [targeted evidence](testing/HAVEN_SPONSORSHIP_PARTICIPATION_FIX_20261220.md).


### 2026-12-21 - Shared address / HAVEN delivery consent correction

Address return links accept only the canonical local HAVEN contributions path with a valid sponsorship UUID and delivery-consent marker. No automatic address selection or recipient consent. Existing owner-only address operations remain enforced; archived addresses cannot be newly approved for sponsorship delivery. Foreign-address denial and archival tests passed; temporary rows removed. See [evidence and limitations](testing/SHARED_ADDRESS_HAVEN_FIX_20261221.md).


### 2026-12-21 - HAVEN financial payment correction

Financial payment correction retains ownership/workspace checks, explicit consent snapshots, authoritative amount/currency, immutable database guards and no duplicate tracker setup during initialization. Unknown/mismatched outcomes remain unresolved. Logs record contribution ID/failure type/HTTP status without secrets or payment payloads. Temporary test financial rows rolled back. [Verification](testing/HAVEN_FINANCIAL_PAYMENT_FINAL_CORRECTION.md).


### 2026-12-21 - Confirmed Safepay metadata initialization fix

Real lead-approved diagnostic isolated HTTP 500 `unsupported meta key contribution_id`. SafepaySandboxClient now sends only source=hosted and order_id=<subject UUID> for all modes, preserving domain identity and tracker-based dispatch. One explicitly approved corrected request returned real setup 201, checkout authentication 200 and reporter TRACKER_STARTED for PKR 100; no card entry/payment. All three original contributions remain unchanged/unresolved, and Phase B remains confirmed. [Root cause, evidence and recovery boundary](testing/HAVEN_FINANCIAL_PROVIDER_METADATA_FIX_20261221.md).

## Shared/HAVEN content reconciliation - 2026-12-20

Both branch histories are preserved above. Later applied-migration evidence supersedes historical pending notes. Lifecycle mutations remain disabled; authenticated mutation acceptance is still pending. Current reconciliation and exact verification: [merge verification](testing/SHARED_HAVEN_MERGE_RESOLUTION_20261220.md).


## Shared geography / typed attributes implementation checkpoint — 21 December 2026

Work remains in progress on `feature/shared-location-attributes-ui`; no Git write. See
`docs/testing/LOCATION_ATTRIBUTES_CHECKPOINT_20261220.md` for completion boundaries.
Applied additive geography catalogue/index migrations20261220181825 and20261220191137;
149,680 validated places,249,693 aliases,149,680 provenance records,zero orphans,
seven regions. Two unresolved candidates quarantined;7,761 ambiguous-name groups not merged.
New reference structures deny direct browser-role access; restricted runtime reads public
catalogue metadata and existing owner/version transactions validate new location references.
No existing address/lifecycle migration replay. Lifecycle writes remain disabled.

Public URL scope uses `locationId`; SQL descendants and reviewed memberships filter before
pagination. Remote FORGE discovery remains eligible. Profile/need/resource/task/TROVE/RELAY
and saved-address geographic writes are being integrated into their existing handlers;
old clients preserve stored geographic IDs unless they explicitly replace/clear them.
Legacy text/IDs and order snapshots are retained, never automatically mapped from names.

Actual evidence:25 live restricted-runtime geographic/public-reader/analytics HTTP checks;
44 offline geography/unit/type checks; frontend typecheck; API build. Guest landing sizing
and category checks at five widths passed after waiting for real category data; screenshots
in ignored `tmp/geography-visual` include actual persisted public content. Authenticated
authoring/persistence and workspace visual acceptance have not been run for this change.
Latest source edits require fresh targeted checks; a passing earlier build is not final acceptance.

Typed metadata/persistence across all modes, matching normalization, remaining profile/store/
analytics consumers and comprehensive regression are unfinished. Report compiler maps all
23 TROVE/35 RELAY/40 FORGE headings to existing taxonomy, preserves aliases (`TVs`, `Research`)
and excludes common protected fields/schema recommendations.1,477 mapped category rows
include1,148 exact existing active definitions; two fabric measurements lack an unambiguous
existing child assignment. No typed-attribute metadata migration has yet been applied.
Choice sets are absent in existing1,272 hosted definitions; they must be implemented deliberately,
not falsely claimed as already constrained dropdowns. No readiness claim.

## Final shared-platform demonstration checkpoint — 2026-12-21

Fresh restricted64/read58/cart7/media9 checks pass for the documented subset. Private product bucket remains non-public; nine primary image references work. Automatic review blocked temporary profile/cleanup mutation acceptance; organization-owner authentication and full write/security acceptance remain pending. Known Next.js advisory and undeployed private-analytics hosting are deployment gates. No privilege/RLS/TLS relaxation. [Evidence](testing/FINAL_SHARED_PLATFORM_ACCEPTANCE.md).


## Academic deployment preparation checkpoint — 2026-12-22

Next16.5.3, vulnerablexlsx removal and unzipper0.12.5/cross-spawn7.1.1 patches remove reported npm high/critical findings;14 moderate remain documented. Key isolation/redirect/config tests pass. No role/grant/RLS/migration/TLS relaxation or record write. Containers/hosted acceptance and account quotas remain gates. [Guide/evidence](deployment/PREPARATION_CHECKS.md).


## Shared intelligence security checkpoint — 24 December 2026

Shared ingestion validates bounded event/entity/source/timestamps; derives account from existing JWT and mode from server entity mapping; excludes authenticated self visits and refuses invalid-bearer anonymous fallback. Private source/owner checks precede aggregates; owner responses omit visitor IDs. Anonymous30dayfirst-party IDs are not humans and cannot recognize signed-out owners; no fingerprint/IP analytics/location collection. Browser queue drops on account change, retries are bounded/stable, source failure remains unavailable. Approved migration20261224172243 is applied with API SELECT/INSERT on new private objects only; no runtime attributes/default/Storage/browser grants changed. Existing authenticated Python middleware and named key client reused.22real restricted-role rollback assertions, real-JWT two-account isolation,18browser flows,36database identity/dedup/owner checks, concurrency/retry and API-restart checks passed. No artificial fixture activity remains. HAVEN organization-owner acceptance now passes9genuine manual checks on the correct owned need; the earlier two-account gap is resolved, without saving owner credentials or altering membership/ownership. Raw-retention maintenance and real OS-background-tab acceptance remain separate limitations. [Security/acceptance evidence](testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## TROVE intelligence reader — 25 December 2026

The commercial-intelligence route is seller/store-authorized and read-only, forwarding bounded private sources only to the existing authenticated Python service. Competitor inputs are eligible public asking-price/specification observations only; no competitor identity/performance is returned. No RLS/grant/TLS/CORS/key-placement change. [Boundary and actual verification](testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).


## Prompt03 RELAY resale intelligence - 25 December 2026

The RELAY reader reuses active-account/Professional participation-store-category authorization. Listing and commercial predicates use resolved owners; cross-model or foreign IDs fail404 and ineligible professional accounts403. Duplicate/unknown/invalid filters fail400. SQL is parameterized and bounded; transactions are read-only and released before authenticated private Python calls. No visitors, buyers, messages, contacts, private addresses or provider references return. Hosted existing constraints/indexes/default ACLs/Storage policies and restricted grants were inspected read-only. MCP was unavailable and WSL migration list failed403 missing database_write; no permission bypass, DDL, migration replay or role change. No new browser/Python data access. Full executed evidence and limits are in the RELAY verification report.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

FORGE intelligence uses JWT-derived publisher/task ownership and solver participant predicates; no userId request binding. Solver marketplace output excludes private participant tasks and foreign engagement/compensation/messages/identities. Received ratings require the completed participant pair. Private/no-store output, bounded sources, parameterized SQL, explicit503 pressure and private Python key authentication; no browser table grants or Python DB credential. Supabase MCP history/schema/default ACL/Storage policies inspected; accepted20261224172243 confirmed; no migration, grants or privileged bypass. Existing four-connection pool retained. [Evidence and remaining limits](testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).


## Semantic FORGE/main merge reconciliation — 25 December 2026

Reviewed and resolved 25 files / 30 hunks while preserving Prompt01–04, shared contracts, private ownership boundaries, two-reader FORGE backpressure, connection release and existing HAVEN. No migration, grant, credential, payment, deployment or Git write operation. Earlier reports and the 28-case RELAY/FORGE manual checklist remain preserved; lead sign-off remains pending. [Complete semantic inventory, fresh verification, limitations and merge handover](testing/FORGE_MAIN_MERGE_RESOLUTION_20261225.md). Runtime overlap acceptance remains limited by observed four-connection pool exhaustion; the linked handover distinguishes passed, partial, failed and unavailable checks.


## HAVEN intelligence Prompt05 — 26 December 2026

Prompt05 HAVEN reports retain server-only identity/ownership and restricted SQL/private-Python boundaries. Browser output omits raw visitor/contributor/payment/beneficiary/address records. No new grants, migration, privileged credential, account or lifecycle write. Current saves and visitor-linked contribution attribution remain unavailable. New read-only source gate2 returns explicit retry guidance; four-connection runtime and prior pressure limits remain visible. [Current contract](database/HAVEN_INTELLIGENCE_READ_CONTRACT.md), [actual tests and remaining acceptance](testing/HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE_VERIFICATION.md).

## Analytics startup and recovery — 26 December 2026

Python launcher requires the existing API key, rejects mismatch/short/missing configuration, binds loopback and refuses occupied ports; no secret files/output/browser env. Read recovery is GET-only, at most3attempts, cancellation/deadline bounded, with no retries of authorization failures or business writes. No cache/identity/grant/schema/topology change. [Security and actual verification](testing/ANALYTICS_RELIABILITY_20261226.md).

Analytical reads have a separate bounded20/account/minute quota; seller command quota stays60/minute. Endpoint authorization remains required; Retry-After discloses duration only. Whole-load deadline includes stalled session resolution; stale/cancelled results remain suppressed.

Workspace GETs use a separate bounded60/account/minute policy after real category/management429 diagnosis. Seller commands retain their original policy; only the non-sensitive Retry-After response header is exposed to existing allowed CORS origins. Auth callback code was inspected but not modified.


## RELAY analytical GUI consistency — 26 December 2026

RELAY GUI acceptance used existing approved accounts and GET/OPTIONS business API requests only; no record/event/shop/media writes. Native dialog isolates editing controls and preserves explicit save/upload actions. Native-history tab changes do not replace API authorization. No schema, privilege, credential or Storage change. [Actual checks, limits and manual steps](testing/RELAY_ANALYTICS_GUI_20261226.md).


## Marketplace workspace navigation refinement — 28 December 2026

Sidebar identities use existing authenticated owner reads and existing shop logo delivery. Auth changes clear old identity; async sequencing prevents stale replacement, object URLs are revoked and auth subscriptions cleaned up. No token/credential export, new privileged client, policy/grant change, migration, business-record mutation or deployment. Sidebar presentation grants no access. [Sidebar handover](testing/WORKSPACE_SIDEBARS_20261228.md).


HAVEN local acceptance authentication is now reusable: owner-entered password is DPAPI-encrypted outside the repository with owner/SYSTEM-only ACL. The existing Python and browser login methods load it privately in memory; genuine API identity/organization ownership and two fresh browser sign-ins passed. No password reset, account creation, auth-policy change, cookie/token export or Git write occurred. Final sidebar evidence is recorded in the 28 December sidebar handover.


## Corrective theme restoration — 28 December 2026

Removed the unintended device-dark management navigation override and restored original TROVE tokens/proportions. Preserved identities, semantic icons, existing local analytical dark palettes and all domain contracts. Analytical appearance now persists through the existing panel selectors using a non-sensitive local preference. No API, schema, dataset, calculation, privilege or deployment change. This supersedes earlier sidebar dark-mode acceptance claims. [Evidence and verification](testing/THEME_RESTORATION_20261228.md).


## Qualified non-functional verification — 29 December 2026

The complete Word-document reconciliation contains 247 controls across 18 sections: 3 locally verified, 2 implemented/not fully verified, 173 partial, 2 not implemented, 36 blocked and 31 justified not applicable. These are whole-control classifications, not an absence of existing JWT/ownership protections. Password minimum is eight; hosted enforcement, current database policies/grants, MFA/BFF/revocation, real malware scanning and operational restore/alerts remain gated. See security/FINAL_SECURITY_VERIFICATION.md and testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md.


## Non-functional continuation checkpoint — 29 December 2026

Current verified continuation supersedes the initial non-functional handover: enforced production script nonce CSP; optional provider TOTP and recent-AMR account-security actions; actual JWT-policy fixtures; bounded account/reference read coalescing and owner-only media-signing batches; account/input-scoped Python result caching; safe telemetry and actual Npgsql pool observations; fail-closed local clamd adapter with simulated protocol coverage. Media and selected analytical handlers release read-only DB leases before external I/O; upload/mutation transaction boundaries remain unchanged.

The [final handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md), [96-point ledger](testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md), [247-control matrix](security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv), [performance measurements](performance/FINAL_PERFORMANCE_BENCHMARKS.md) and [read-only database audit](database/NON_FUNCTIONAL_READONLY_AUDIT_20261229.md) distinguish evidence from incomplete coverage. The explicit password minimum is8characters; existing login unchanged. No Git writes, migrations, provider settings, new payments, genuine record deletion or BFF activation. Production approval is not granted.

## Current security checkpoint - 30 December 2026

The latest A-M handover supersedes stale TLS/BFF/test/count statements above. Ledger A23complete/71partial/2blocked; Word Ledger B5verified/2unverified/174partial/35blocked/31N/A.415 Python tests,433 anonymous protected-endpoint checks,3 genuine existing-account BFF cases,50 isolated BFF assertions and61 isolated revocation decisions pass. Actual category guard owner/mode/query checks pass. Prospective minimum remains8Unicode code points/72UTF8 bytes; existing login/provider settings/factors unchanged.

Restricted VerifyFull succeeds with the official CA in isolation; normal Require policy unchanged. Existing private business Data API exposure is denied, while90 backend-private tables without RLS remain a defense-in-depth gap. Real AV absent; global BFF/revocation, recovery and external alerts not activated. Monitoring uses actual Npgsql metrics and safe code identifiers; no raw SQL/secret/exception message output. See testing/NON_FUNCTIONAL_LEAD_ACTIONS.md for only the genuine lead gates and security/FINAL_SECURITY_VERIFICATION.md for dependency and verification qualifications.


## Configuration 01 transport correction - 30 December 2026

This supersedes the earlier normal Require policy statement: local API now uses verified VerifyFull and the downloaded official CA. Both native wrong-CA and wrong-hostname rejection pass. Actual backend segment remains ssl=false; no hosted enforcement change or end-to-end TLS claim. Protected DPAPI rollback and owner/SYSTEM trust-anchor DACLs remain external. Whole-point/control classifications unchanged.


## Configuration 03 security preservation - 30 December 2026

MCP maintenance owner access restored; restricted runtime still cannot act as owner/read migration history. No DDL, role expansion, migration entry, provider/password/SSL-enforcement change or genuine business write. Exact duplicate preflight passes; concurrent execution/history procedure requires lead section6 approval. Auth decisions supplied by lead (8/OTP600/TOTP enabled, retained rate/session settings, CAPTCHA deferred, leaked-password unavailable) are recorded as reported, with genuine factor acceptance pending. [Current handover](database/CONFIGURATION_03_INDEXING_HANDOVER.md).


## Configurations 04/05 current authentication checkpoint - 30 December 2026

Supersedes earlier local plaintext-demo-credential gaps: community/professional/HAVEN now share the established external CurrentUserDPAPI store, owner/SYSTEM ACLs, private Node/Python/C# adapters and no plaintext fallback. Genuine3account/10workspace acceptance preceded password-field retirement; same passwords/identities preserved. Public Auth settings/normal SDK confirm auto-confirm, provider flags and3600second issued JWTs; other supplied hosted settings remain lead-reported. MFA/Google/recovery mutation acceptance is not inferred from fixtures or enabled flags. Duplicate-index removal deferred, no DDL/history repair. See security/CONFIGURATION_04_AUTHENTICATION_VERIFICATION.md and security/CONFIGURATION_05_LOCAL_CREDENTIAL_PROTECTION.md.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 uses read-only metadata/aggregates only:130app/ref tables,420indexes,83hosted migrations,8buckets/203objects; no records/object paths or secrets exported.11synthetic SQLite recovery tests pass, not Supabase acceptance. Exact destination/encryption/sensitive export/isolated target gates remain; no role/provider/schema/security configuration changed. Current services preserved healthy.


## Configuration07 scoped hardening — 30 December2026

Fresh catalogue distinguishes90missing app RLS policies from actual access: browser app/ref schema/table/column privileges remain denied. New actor-transaction helper and optional actual ASP.NET session guard are isolated preparation; no route opt-in/hosted policy or session invalidation. Dedicated-definer persistent denial/cutoff SQL is proposed without runtime Auth/table grants. No positive revocation cache or privilege/pool increase. Actual PostgreSQL acceptance and writer/provider integration remain open, with operational backup deferred. See security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md and security/CONFIGURATION_07_SESSION_REVOCATION.md. Ledger96/247totals unchanged.


## Configuration08 isolated HttpOnly/BFF — 31 December2026 PKT

Actual Next default-off boundary uses opaque HttpOnly handles, supported per-session server Supabase SDK/PKCE, synchronizer CSRF+canonical Origin/Host/Referer/fetch metadata, explicit proxy mappings and bounded no-store responses. No JWT/refresh token returned by auth JSON/cookies/debugging; browser receives only opaque handle and a separate CSRF nonce. Normal browser-token path remains and no global HttpOnly/XSS-theft elimination is claimed. ASP.NET authorization unchanged. New110synthetic assertions and actualNext/media acceptance distinguish genuine reads from provider mutation fixtures. Matching stale503 remains legitimate; source classification retains120s. No RLS/revocation/provider/migration/role/payment/Git changes. security/CONFIGURATION_08_HTTPONLY_AND_BFF.md contains limitations and current gates.


## Configuration08A — 31 December2026 PKT

Matching refresh now has source-level persisted participant eligibility and a dedicated per-subject budget; no new administrator role or JWT-metadata authorization. Isolated limiter/cache/scoring checks pass, but no additional genuine POST was allowed after the single409. An unrelated evaluator remains outside this local runtime; sustained freshness fails. No global BFF/RLS/revocation/role/provider/schema change.

See [the A–L handover](testing/CONFIGURATION_08A_HAVEN_MATCHING_STABILIZATION.md).


## Configuration08B — 31 December 2026 PKT

Correction: lock conflicts and Supavisor application_name did not establish an independent remote runtime in08A. Current native process/source registration and ordinary scheduled commits are verified; direct OS/backend-PID binding is prepared but not loaded. Pause control defaults on and affects only scheduling, not JWT/participant checks/manual evaluation/reads. No new role, pool, provider change or global guard. API-only restart is blocked by shared-console concurrently -k coupling; additional group restart permission is required.


### Configuration08B authorized independent-runtime continuation —31 December2026

The lead authorized graceful separation of the concurrently -k group. Web3000
PID23688 and analytics8000 PID19720 now survive API-only restart. A normal
scheduled API12988 cycle directly correlated PostgreSQL backend3981385 and lock
72006001/transaction05:38:08.221295Z; it committed in47.730s with227 commands.
Current API11704 logs one worker, scheduling explicitly paused. Read-only samples
over a full scheduler interval found no matching lock or stamp advance. All
general/DB health checks200 and approved HAVEN identity/ownership reads passed.
VerifyFull/session5432/pool4 retained. No refresh POST has been issued. Previous
orchestration-permission/unloaded-source blockers are superseded; explicit one-POST
approval and genuine isolated PostgreSQL equivalence remain outstanding. Snapshot
age grows beyond120s while paused, as designed; no freshness extension. See
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md for current evidence,
operational side effects and default-scheduler restoration. No acceptance totals
changed, Configuration06 backup still deferred, Configuration09 not started.


### Configuration08B final approved operational execution —31 December2026

Exactly one explicitly approved prepared-runner refresh POST returned200 in
87.979s; API11704/backend3984711 committed,229 measured client commands,
87.460s post-commit snapshot age and32.540s remaining freshness. No retry.
Protected counts, decisions, notification uniqueness and financial/sponsorship/
allocation canonical digests matched before, immediately after and after observation.

Normal scheduling is restored on independent API18936 (one worker/true);
web23688 and analytics19720 retained their identities; final general/DB health200.
The365.939s authenticated observation records all19 samples per endpoint:
matching13x200/6x503, analytics12x200/7x503; six worker cycles committed, recorded
acquisition failures/pool timeouts0. Overall PARTIAL; sustained120s freshness FAIL.
No semantics extension or clean-window resampling. Genuine isolated PostgreSQL
equivalence remains unverified; Configuration06 backup remains deferred.

Unexpected hosted history drift:83 before/immediately after POST,84 after the
window; new20261231060331 shared_account_theme_preference, actor unverified.
This agent performed no migration/DDL/history write; no repair attempted. Treat
environment isolation as PARTIAL and seek lead review. Exact current criteria,
all response samples, durations, metrics, digests and limitations:
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md. Previous waiting-
approval/paused-service notes are historical. No Git writes or Configuration09;
96/247 acceptance totals unchanged.


### Configuration09 upload and resource security —31 December2026

Existing clamd adapter reused, still default-off. Multipart filename/type/content/
size admission now runs even without scanning; two active upload requests and two
direct-object verifications, no waiting queues, bounded deadlines and actual-byte
validation. WebP dimensions and CSV formula-prefix escaping strengthened.
Backend build0 warnings/errors; UploadScanning55 isolated (including real ASP.NET
buffer cleanup, fake engine/Storage); SharedAccount50; Python23; frontend typecheck
pass/lint0 errors5 unchanged-file warnings; live12/12 negative/read-only checks.
No genuine engine/EICAR or durable quarantine acceptance. No private files sent
externally. Seven buckets private, shop bucket public, hosted limits/policies
unchanged. Current machine8072MiB total/941MiB available; installation not safe
against cited engine guidance. See CONFIGURATION_09_HANDOVER.md,
CONFIGURATION_09_RESOURCE_CAPACITY.md and CONFIGURATION_09_MALWARE_SCANNING.md
under docs/security. No status promotion:96 totals23/71/2;247 totals5/2/174/35/31.
Full requirement bodies preserved. No evaluator/freshness changes or additional
refresh; backup/global security activations remain deferred. Stop at09.


### Configuration10 — 31 December 2026

Application/framework console output now uses a bounded metadata boundary; persistent audit integrity and provider-wide Auth/Storage log coverage remain separate, incomplete controls. No external telemetry or destructive retention was activated. [Operational contracts and limitations](security/MONITORING_BACKUP_AND_RETENTION.md#configuration10--31-december-2026).


### Configuration11 integrated review — 1 January 2027

Latest acceptance is PARTIAL, without production sign-off. Only10.1moves to verified after descriptive-only AI applicability review; updated247totals6/1/174/35/31and unchanged96totals are reconciled in the existing ledgers. Preserve ownership/CSP/VerifyFull/pool4 and deferred global controls. [Current integrated handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration11-integrated-acceptance--1-january-2027) supersedes earlier readiness summaries, not their historical failures/measurements.

### Configuration12A disposition — 1 January2027

This supersedes the earlier instruction to wait for a Pillow patch for this
application: the production and supported academic dependency chain now excludes
Pillow/Matplotlib/Seaborn through an authorized PNG-renderer replacement. Local
runtime/development/installed-environment audits return0/no known vulnerabilities;
actual repaired-branch Linux CI and post-merge main verification remain mandatory.
No audit exception or security status promotion was applied. Bandit’s unchanged
`-ll` gate passes; its all-severity report retains one lowB405 import warning in
academic SVG construction (Element/SubElement/tostring only, no XML parsing).
Web still has9moderate advisories,0high/critical. Original96=23/71/2 and
247=6/1/174/35/31; theme migration provenance,83/84history visibility, five timestamp
mappings, both promotion indexes, native recovery, isolated PostgreSQL and global
security activation boundaries remain unchanged. No hosted mutation/deployment.
Lead: review/stage only the explicit paths, create the reconciliation PR manually,
require all four jobs green, then verify actual merged main. Programme remains
PARTIAL/production NOT READY. [Evidence and exact handover](testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12a--integration-repair-and-pillow-independent-rendering--1-january-2027).
