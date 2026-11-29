# UI stories

The local Blazing Story catalog previews UI components in a browser without
starting the MAUI app or accessing financial data.

Requirements: .NET 10 SDK and Node.js/npm. From the repository root, run:

```powershell
npm ci --prefix src\NetWorthTracker.UI\node
npm run build:css --prefix src\NetWorthTracker.UI\node
dotnet run --project src\NetWorthTracker.Stories\NetWorthTracker.Stories.csproj
```

Open the URL printed by the server, then select **Components > Page Header**.
Use the browser's responsive tools to inspect desktop and mobile widths. Run
the CSS build again after changing UI styles or adding Tailwind classes.

The story host uses the app's Syncfusion registration. If a license is needed,
provide it through the `Syncfusion__LicenseKey` environment variable rather
than committing it. Browser previews can differ from the MAUI WebView and
visual review is manual; there are no screenshot regression checks.
