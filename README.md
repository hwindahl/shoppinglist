# ShoppingList
Demo app for a simple shopping list. It contains an API (.NET 10) to serve data from a SQL database and frontend (React + TypeScript + Pico CSS) to show and manage the data. It requires login to see the data and a separate admin role to change the data.

For authentication and authorization, ASP.NET Core Identity is used. Database access uses Entity Framework.

## How to use

```
# start database server (MSSQL)
docker compose up db -d

# prepare admin and user passwords for development
cd api/ShoppingList.Api
dotnet user-secrets init
dotnet user-secrets set "Seed:AdminPassword" "<pwd>"
dotnet user-secrets set "Seed:UserPassword" "<pwd>"

# run the integration tests
cd api/ShoppingList.Api.Tests
dotnet test

# start API
cd api/ShoppingList.Api
dotnet run

# start frontend
cd frontend
npm run dev

```

## Development
- Run in development mode by setting ASPNETCORE_ENVIRONMENT to "Development"
- Handles Entity Framework migrations and the seeding of regular and admin user to the database during startup
- Includes Scalar for API debugging
- Contains a project for integrations tests that spins up the database in a testcontainer and runs the api, asserting all auth endpoints and validation rules. For a production envrionment, include them in CI/CD workflows.

## Security
- Using ASP.NET Core Identity with users and passwords (hashed) in the database. 
    - The solution demonstrates how to use authentication and authorization with support for different roles (admins and regular users). It could be made even more granular to authorize certain rows in the table based on requirements. 
    - Rate limiting for large amounts of login attempts to different users. If the application is put behind a reverse proxy, it should forward "ForwaredHeaders". 
    - Brute force attack prevention for one login: the account is locked for 5 minutes after 5 failed logins.
    - For this demo, account registration is turned off since it does not contain any email validation. The same goes for token refresh, password reset and 2FA.
    - A session cookie is used for the authentication and expires after 30 minutes of inactivity.
- It is important to keep track of all package dedependecies, make sure they are updated to its latest versions and that packages has no known  vulnabilites. .NET 11 has been released but staying with .NET 10 for now.
- Frontend validation: Mostly for user experience, since the frontend isn't completly securable anyway.
    - Hiding functionality for admin roles is cosmetic only, the real security check is happening in the API.
- API validation: Uses SQL parameters to prevent SQL injection attacks. The database has the same field length limits. 
- The API invalidates the session on the server on logout, and it validates the auth cookies security stamp every 30 seconds (a trade-off between how fast a logout takes effect everywhere and one database lookup per request). This to prevent the cookie to be used by another user on a shared computer.
- Integration tests that asserts authentication, item authorization and validations.


## Security TODO
- Switch to https instead of http
- For use in an enterprise environment, switch to an auth provider such as Active Directory, Microsoft Entra ID etc.
- Implement registration, password management and MFA support
- Production environment
    - If possible, restrict network access to the database for the API only so that is not publicly accessible over the Internet
    - For the database, don't use the SA or another user with db_owner, dbmanager or loginmanager roles, set up a new user with db_reader and db_writer roles only.
    - Run the API as an identity with RBAC implemented to only allow access to the database.
    - Use separate environments for test and production
    - Keep OS and tools updated
    - Protect adminstration interfaces
- Add paging to /items
- Implement access and data change logging
- Implement vulnerability scanning on the repository and set up routines to check them.
- After 5 attempts, a real account answers "LockedOut" while an unknown email keeps answering "Failed" so an attacker can tell which emails exists. And anyone can lock out a known account, such as the admin account. At least consider to retuen "Failed" in both cases.
- Prevent DDoS attacks in the production networking infrastructure, such as Azure Front Door. 


## GDPR
- Email addresses for the users are stored unhashed in the database. It is needed for the authentication to work but there should be an option to delete the user upon request from the user. 
- Any logs written by the application should never include email, it a reference to the user is needed is may be better to use the id instead. (It is actually logged in the seeding code for develepment environment only)
- The email address should be protected with https support (Encryption in transit) as mentioned above.
- The email address could be stored as an encrypted value (Encryption at rest)
- Monitor the recent logins of each user and make a habit of deleting old users.

