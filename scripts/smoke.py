"""Run against a running demo instance. Requires Python Playwright and Chromium."""
import os
import sys
from playwright.sync_api import sync_playwright

base = sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5188"
with sync_playwright() as engine:
    browser = engine.chromium.launch(executable_path=os.getenv("CHROMIUM"), args=["--no-sandbox"])
    page = browser.new_page()
    errors = []
    page.on("pageerror", lambda exc: errors.append(str(exc)))
    page.goto(base)
    page.get_by_role("heading", name="Welcome back, teacher.").wait_for()
    page.get_by_text("Start a teaching session").click()
    page.get_by_text("Teach this topic").first.click()
    page.locator("textarea").fill("IP addresses help routers forward packets between networks. MAC addresses identify interfaces on the local link.")
    page.get_by_text("Send explanation").click()
    page.get_by_text("What happens to the addresses").wait_for()
    page.get_by_role("button", name="Find My Mistake").click()
    page.get_by_text("Where did I go wrong?", exact=False).wait_for()
    page.locator("textarea").fill("They do different jobs. A router uses a new link-layer header on its outgoing link.")
    page.get_by_text("Send explanation").click()
    page.get_by_role("button", name="Finish session").click()
    page.get_by_text("ILLUSTRATIVE SCORE", exact=True).wait_for()
    result = page.url
    page.get_by_text("Read the session transcript").click()
    page.get_by_text("They do different jobs.", exact=False).wait_for()
    page.get_by_role("link", name="View session history").click()
    page.locator(f'a[href="{result.removeprefix(base)}"]').click()
    page.get_by_text("ILLUSTRATIVE SCORE", exact=True).wait_for()
    outsider = browser.new_page()
    outsider.goto(result)
    outsider.get_by_role("heading", name="Report unavailable").wait_for()
    page.set_viewport_size({"width":390, "height":844})
    for path in ["/", "/topics", "/history", "/settings", "/challenge"]:
        response = page.goto(base + path)
        assert response.ok and page.locator("h1").is_visible(), path
        assert page.evaluate("document.documentElement.scrollWidth <= innerWidth"), path
    page.get_by_text("Start challenge").last.click()
    page.get_by_text("Every for loop", exact=False).wait_for()
    assert not errors, errors
    print("Browser workflow, persistence, record isolation and mobile navigation passed.")
