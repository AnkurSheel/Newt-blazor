# bUnit component tests

Use bUnit only for meaningful user interactions. Prefer rendering the page or route with real child components and mocked underlying services. Isolate a component when it owns a distinct interaction, such as a pending save or retry, that the page journey does not already cover.

Register doubles through the project test helper before rendering. Drive the action with `ClickAsync()` or `ChangeAsync(...)`. Check the resulting visible state, feedback or navigation. Use accessible roles and labels and wait for asynchronous updates. Avoid styling selectors, standalone render checks and static markup snapshots.

A bUnit click can invoke a disabled button's handler. Check `button.HasAttribute("disabled")` directly when testing availability.
