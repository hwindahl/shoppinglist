# ShoppingList
Demo app for simple shopping list. It contains an API (.NET 10) to serve data from a SQL database and frontend (React + TypeScript) to show and manage the data. It requires login to see the data and a separate admin role to change the data.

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

# start API
dotnet run

# start frontend
cd frontend
npm run dev

```

## Development
Running with the ASPNETCORE_ENVIRONMENT set to "Development":
- Handles Entity Framework migrations and the seeding of regular and admin user to the database during startup
- Includes Scalar for API debugging

It contains a project for integrations tests that spins up the database in a testcontainer and runs the api, asserting all auth endpoints and validation rules. For a production envrionment, include them in CI/CD workflows.

## Security
- Using ASP.NET Core Identity with users and passwords (hashed) in the database. 
    - The solution demonstrates how to use authentication and authorization with support for different roles (admins and regular users). It could be made even more granular to authorize certain rows in the table based on requirements. 
    - Rate limiting for large amounts of login attempts to different users.
    - Brute force attack prevention for one login: the account is locked for 5 minutes after 5 failed logins.
    - For this demo, account registration is turned off since it does not contain any email validation. The same goes for token refresh, password reset and 2FA.
- It is important to keep track of all package dedependecies, make sure they are updated to its latest versions and that packages has no known  vulnabilites. .NET 11 has been released but staying with .NET 10 for now.
- Frontend validation: Mostly for user experience, since the frontend isn't completly securable anyway.
    - Hiding functionality for admin roles is cosmetic only, the real security check is happening in the API.
- API validation: Uses SQL parameters to prevent SQL injection attacks. The database has the same field length limits. 
- The API invalidates the session on the server on logout, and it validates the auth cookies security stamp on each request. This to prevent the cookie to be used by another user on a shared computer.
- Integration tests that asserts authentication, item authorization and validations.


## Security TODO
- Switch to https instead of http
- Implement auth provider for enterprise applications (such as Active Directory, Microsoft Entra ID etc)
- Implement registration, password management and MFA support
- Production environment
    - If possible, restrict network access to the database for the API only so that is not publicly accessible over the Internet
    - For the database, don't use the SA or another user with db_owner, dbmanager or loginmanager roles, set up a new user with db_reader and db_writer roles only.
    - Run the API as an identity with RBAC implemented to only allow access to the database.
- Implement access and data change logging
- Implement vulnerability scanning on the repository and set up routines to check them.






