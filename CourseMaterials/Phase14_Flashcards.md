# Phase 14: Authentication & Authorization - Flashcards

These flashcards are designed to help you study the core concepts from Phase 14.

---

## Flashcard 1: Authentication vs Authorization
**Question:** What is the difference between Authentication and Authorization?
**Answer:** Authentication is verifying "Who you are" (e.g., verifying a username/password and issuing a JWT). Authorization is verifying "What you can do" (e.g., checking if the authenticated user has the 'Teller' role before letting them view an account).

---

## Flashcard 2: JWT (JSON Web Token) Structure
**Question:** What are the three parts of a JWT? Is the payload encrypted?
**Answer:** Header, Payload, and Signature. The payload is **Base64URL encoded, NOT encrypted**. Anyone can decode it. You should never put sensitive data (like passwords or SSNs) in the JWT payload.

---

## Flashcard 3: Refresh Tokens
**Question:** Why do we use Refresh Tokens instead of just giving the JWT a 1-year lifespan?
**Answer:** If an access token is stolen, the attacker can use it until it expires. Therefore, access tokens should be short-lived (e.g., 15 mins). When it expires, the client uses a long-lived, securely stored Refresh Token to request a new access token without forcing the user to log in again.

---

## Flashcard 4: Policies vs Roles
**Question:** In ASP.NET Core Authorization, why are Policies often preferred over Roles?
**Answer:** Roles (`[Authorize(Roles = "Admin")]`) are rigid. Policies (`[Authorize(Policy = "CanTransferFunds")]`) are flexible. A Policy can check roles, but it can also check claims, business hours, account ownership, or age, making it far more powerful for enterprise rules.

---

## Flashcard 5: OAuth2 / OpenID Connect
**Question:** In an enterprise setting, why is it better to use an Identity Provider (like IdentityServer, Auth0, or Entra ID) rather than writing your own login endpoints?
**Answer:** Security is hard. Identity Providers centralize credential management, enforce MFA, handle password resets, and issue tokens securely following OAuth2/OIDC standards, meaning your API never has to touch the user's raw password.
