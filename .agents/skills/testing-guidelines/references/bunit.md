# bUnit component tests

With `BunitContext`, register service doubles in `Services` before rendering the component. Drive interactions with `Click()` or `Change(...)`. Check rendered text, semantic elements, and accessible attributes. Avoid selectors tied to styling.

A bUnit click can invoke a disabled button's handler. Check `button.HasAttribute("disabled")` directly when testing availability.
