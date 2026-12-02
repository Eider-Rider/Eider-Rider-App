import { expect, test } from "@playwright/test";

const createToken = (role: "Driver" | "Passenger") => {
  const payload = Buffer.from(JSON.stringify({ role })).toString("base64url");
  return `eyJhbGciOiJub25lIn0.${payload}.signature`;
};

test("landing page links to sign-in and registration", async ({ page }) => {
  await page.goto("/");

  await expect(page.getByRole("heading", { name: "Eider Rider" })).toBeVisible();
  await page.getByRole("link", { name: "Login" }).click();
  await expect(page).toHaveURL(/\/Login$/);
  await expect(page.getByRole("heading", { name: "Log in" })).toBeVisible();

  await page.goto("/");
  await page.getByRole("link", { name: "Register" }).click();
  await expect(page).toHaveURL(/\/Register$/);
  await expect(page.getByRole("heading", { name: "Register" })).toBeVisible();
});

test("driver registration submits to the driver endpoint", async ({ page }) => {
  let submittedBody: Record<string, string> | undefined;
  await page.route("**/users/register/driver", async (route) => {
    submittedBody = route.request().postDataJSON();
    await route.fulfill({ status: 201, contentType: "application/json", body: "{}" });
  });

  await page.goto("/Register");
  await page.getByLabel("Username").fill("Test Driver");
  await page.getByLabel("Email").fill("driver@example.com");
  await page.getByLabel("Phone number").fill("+48123456789");
  await page.getByLabel("Password").fill("SecurePassword123!");
  await page.getByRole("combobox", { name: "Account type" }).click();
  await page.getByRole("option", { name: "Driver" }).click();
  await page.getByRole("button", { name: "Sign up" }).click();

  await expect(page).toHaveURL(/\/Login$/);
  expect(submittedBody).toEqual({
    username: "Test Driver",
    email: "driver@example.com",
    phoneNumber: "+48123456789",
    password: "SecurePassword123!",
  });
});

test("signing in after a protected-route redirect returns the driver to route creation", async ({ page }) => {
  await page.route("**/users/login", async (route) => {
    await route.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        accessToken: createToken("Driver"),
        refreshToken: "test-refresh-token",
      }),
    });
  });

  await page.goto("/Driver");
  await expect(page).toHaveURL(/\/Login$/);
  await page.getByLabel("Email").fill("driver@example.com");
  await page.getByLabel("Password").fill("SecurePassword123!");
  await page.getByRole("button", { name: "Log in" }).click();

  await expect(page).toHaveURL(/\/Driver$/);
  await expect(page.getByRole("heading", { name: "Create a route" })).toBeVisible();
});

test("driver creates a route with its addresses, coordinates, and times", async ({ page }) => {
  await page.addInitScript((token) => {
    localStorage.setItem("token", token);
    localStorage.setItem("refreshToken", "test-refresh-token");
  }, createToken("Driver"));

  let submittedBody: Record<string, string | number> | undefined;
  await page.route("**/routes/create", async (route) => {
    submittedBody = route.request().postDataJSON();
    await route.fulfill({ status: 201, contentType: "application/json", body: JSON.stringify("route-id") });
  });

  await page.goto("/Driver");
  await page.getByLabel("Start address/name").fill("Wroclaw");
  await page.getByLabel("Start latitude").fill("51.1079");
  await page.getByLabel("Start longitude").fill("17.0385");
  await page.getByLabel("Destination address/name").fill("Olesnica");
  await page.getByLabel("Destination latitude").fill("51.2136");
  await page.getByLabel("Destination longitude").fill("17.3895");
  await page.getByLabel("Departure time").fill("2030-01-01T10:00");
  await page.getByLabel("Arrival time").fill("2030-01-01T11:00");
  await page.getByRole("button", { name: "Create route" }).click();

  await expect(page.getByText("Route created successfully.")).toBeVisible();
  expect(submittedBody).toMatchObject({
    startAddressName: "Wroclaw",
    startLongitude: 17.0385,
    startLatitude: 51.1079,
    endAddressName: "Olesnica",
    endLongitude: 17.3895,
    endLatitude: 51.2136,
  });
  expect(new Date(submittedBody!.departureTime).toISOString()).toBe("2030-01-01T10:00:00.000Z");
  expect(new Date(submittedBody!.arrivalTime).toISOString()).toBe("2030-01-01T11:00:00.000Z");
});
