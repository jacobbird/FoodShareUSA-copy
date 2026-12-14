# Manual checkout flow

Use a Windows target, Android emulator/device, or iOS simulator/device with the API reachable from the app.

## Setup

1. Start the API from the repository root:
   `dotnet run --project FoodShareUSA.Api/FoodShareUSA.Api.csproj`
2. Set the MAUI `ApiSettings:BaseUrl` to the API address appropriate for the target:
   - Windows: `https://localhost:<port>/` or the configured local API URL.
   - Android emulator: use the host loopback address exposed to the emulator, commonly `https://10.0.2.2:<port>/`.
   - Physical device or iOS simulator: use the development machine's LAN IP and ensure the device trusts the development certificate, or use a reachable HTTPS endpoint.
3. Launch the MAUI app on the selected device or simulator.

## Checkout success

1. Sign in if the current build requires authentication.
2. Open a restaurant and add at least two menu items, including a quantity greater than one.
3. Open **Cart** and verify item names, quantities, line totals, item count, and order total.
4. Navigate away from the app or terminate it, relaunch it, and open **Cart** again.
5. Verify the cart contents and total were restored from local storage.
6. Open **Checkout**, verify the displayed items and total, and select **Place order**.
7. Verify a confirmation containing the created order ID appears and the cart is empty after the successful response.
8. Confirm the API log contains `POST /api/orders` and that the response is `201 Created`.

## Network retry and failure preservation

1. Add an item to the cart and open **Checkout**.
2. Stop the API or temporarily make the API base URL unreachable.
3. Select **Place order** and wait for the retry sequence to complete.
4. Verify an error message appears and the cart contents remain unchanged.
5. Restart the API or restore the correct base URL.
6. Select **Place order** again and verify the order succeeds and the cart clears only after success.
7. If the API request is interrupted and retried, verify the client sends the same `Idempotency-Key` for the order attempts.

## Result recording

Record the target (Windows, Android, or iOS), OS version, API URL mode, success/failure result, and any device or certificate errors.
