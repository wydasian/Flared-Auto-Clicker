import { test, expect } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";
for (const width of [390, 1440]) {
  for (const path of [
    "/",
    "/features/",
    "/download/",
    "/documentation/",
    "/changelog/",
  ]) {
    test(path + " at " + width, async ({ page }) => {
      const errors: string[] = [];
      page.on("pageerror", (e) => errors.push(e.message));
      await page.setViewportSize({ width, height: 900 });
      await page.goto(path);
      await expect(page.locator("h1")).toBeVisible();
      expect(
        await page.evaluate(
          () => document.documentElement.scrollWidth <= innerWidth,
        ),
      ).toBe(true);
      const issues = (
        await new AxeBuilder({ page })
          .withTags(["wcag2a", "wcag2aa", "wcag21aa"])
          .analyze()
      ).violations;
      expect
        .soft(
          issues.map(
            (v) => v.id + " " + v.nodes.map((n) => n.target).join(" "),
          ),
        )
        .toEqual([]);
      if (path === "/") {
        await page.locator('input[type="range"]').first().press("ArrowRight");
        await expect(page.locator("output").first()).toHaveText("21 CPS");
        if (width === 390) await page.locator(".menu").click();
        await page.locator("nav a").nth(1).click();
        await expect(page).toHaveURL(/features/);
      }
      if (path === "/documentation/") {
        await page.locator("summary").nth(1).click();
        await expect(page.locator("details").nth(1).locator("p")).toBeVisible();
      }
      expect(errors).toEqual([]);
    });
  }
}
