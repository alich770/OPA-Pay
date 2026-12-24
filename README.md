# OPA Pay

**[Ali Mohamad Chaanani](https://github.com/alich770)** · Digital wallet simulation

An ASP.NET Core MVC course project for managing wallets, saving beneficiaries and sending transfers in USD, EUR and LBP. Clients can print receipts and check notifications. Administrators approve agents who complete mobile pickups.

This is a classroom simulation. Keep it on localhost and use invented details. Do not enter real financial or identity data.

## Start on Windows 10 Pro

1. Install the [Windows .NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) for your processor. For a typical 64-bit Intel or AMD PC, choose **x64 SDK**. The project targets `net9.0`.
2. Extract the ZIP into a writable folder. Double-click **Start-OPA-Pay.cmd** beside `OPA_Pay.sln`. The first run needs internet for NuGet packages.
3. Wait for **Now listening on**, then visit [http://localhost:5286](http://localhost:5286). Keep the terminal open. Press **Ctrl+C** there to stop.

The equivalent PowerShell command from the folder containing the solution is

```powershell
dotnet run --project .\OPA_Pay\OPA_Pay.csproj --launch-profile demo
```

The **demo** profile uses SQLite in Development. It creates `OPA_Pay\App_Data\opa-demo.db` and keeps accounts between runs. To start fresh, stop the app and move the whole `App_Data` folder outside the repository. The next start creates a new database. No database server, Stripe account, API key or Visual Studio installation is required for this profile.

## Try a transfer

1. Choose **Register**, use a fictional email such as `first@example.test`, choose **Client** and **USD**, and set a test password of at least six characters. The first wallet receives 100 simulated units in the chosen currency.
2. Open **Mobile Transfer**, select the USD wallet and use a fictional name and a valid demo number such as `2025550111`. Send **10.50**. With the initial fee of 2% plus 1, the remaining USD balance should be **88.29**. Open **Receipts**, **Transactions** and **Notifications**.
3. For a currency conversion, register another client with EUR in a private browser window. Copy its wallet number from **Accounts**. In the first window, add that person under **Beneficiaries**, then use **Transfers** to send **11.25** to the saved account. The initial EUR rate of 0.92 yields **110.35 EUR** for the second wallet, including its starting balance. Rates are sample values.

### Optional agent and administrator flow

Register an **Agent** from another session. To create a local administrator, stop the app and run these commands in PowerShell from the solution folder. Use an unused email and enter a new test password of at least six characters at the prompt.

```powershell
$env:SeedAdmin__Email = 'admin@example.test'
$pass = Read-Host 'Choose a temporary local admin password' -AsSecureString
$env:SeedAdmin__Password = [System.Net.NetworkCredential]::new('', $pass).Password
try {
    dotnet run --project .\OPA_Pay\OPA_Pay.csproj --launch-profile demo
} finally {
    Remove-Item Env:SeedAdmin__Email, Env:SeedAdmin__Password -ErrorAction SilentlyContinue
    $pass.Dispose()
}
```

Sign in as that admin, choose **Approve Agents**, and approve the new agent. Sign back in as the agent and use **Cash Operations** to complete a pending pickup. The administrator remains in this demo database, so later launches can use the normal launcher. Setting these variables again does not reset a password.

## Optional SQL Server profile

The original SQL Server provider and migrations remain available. Install SQL Server Express 2022 LocalDB if you want to use this separate database. From the solution folder run

```powershell
dotnet run --project .\OPA_Pay\OPA_Pay.csproj --launch-profile http
```

The Development connection uses Windows authentication on `(localdb)\MSSQLLocalDB` and database `OPA_Pay_Local`. The app applies migrations when creating this new LocalDB database. Existing databases with unapplied migrations require review and a backup before manually updating. For another SQL Server instance, set `ConnectionStrings__DefaultConnection` outside source control and provision the schema separately. The SQLite demo never connects to SQL Server.

In the SQL Server profile, new wallets start at zero. The optional Stripe Checkout flow accepts a Stripe test secret only, supplied via `Stripe__SecretKey`. The optional map reads `GoogleMaps__ApiKey` and otherwise lists approved locations. Restrict any browser map key to the required API and local origin. In-app notifications work without SMTP. Keep secrets, databases and generated files out of Git.

## Local setup changes

- Bundled Chart.js 4.5.1 and Font Awesome Free 6.5.1 for local dashboards. Demo forms use a decimal point regardless of the Windows region.
- Added an isolated SQLite demo and a Windows launcher. Only first wallets in the demo receive starting credit. Additional wallets start at zero, with balances assigned by the server.
- Restored the EF Core migration metadata for mobile numbers and transfer methods. Corrected beneficiary and wallet form handling, and updated agent profile edits to use the tracked record.
- Kept one debit per transfer. Pickup commissions use separate transaction entries referencing the transfer in their description. A second entry previously violated the unique transfer link and prevented pickup.
- Removed the fixed administrator password and machine-specific SQL Server name. Stripe stays off in demo mode.

If startup fails, run `dotnet --list-sdks` in a fresh PowerShell window and confirm that a 9.x SDK is installed. If port 5286 is busy, append `-- --urls http://localhost:5287` to the demo command and open the corresponding URL.

## My contribution

For this Saint Joseph University (USJ) course project, I worked on authentication, wallet and beneficiary management, transfers, transaction history and the admin dashboard.

## Copyright and reuse

© 2026 Ali Mohamad Chaanani. All rights reserved for my original contributions.

This project is shared for portfolio review and educational reference. No open-source license is granted for my work. Please ask for permission before copying, modifying, or redistributing it beyond what applicable law or [GitHub’s terms](https://docs.github.com/en/site-policy/github-terms/github-terms-of-service) allow. Do not submit this work as your own.

The [bundled front-end libraries](OPA_Pay/wwwroot/lib) retain their original license files. NuGet packages are subject to their respective licenses.
