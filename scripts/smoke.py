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
    questions = set()
    for turn in range(5):
        question = page.locator(".bubble:not(.teacher) p").last.inner_text()
        assert question not in questions
        questions.add(question)
        if turn == 1:
            page.get_by_role("button", name="Find My Mistake").click()
        if turn == 2:
            page.get_by_role("button", name="Skip question").click()
        else:
            page.locator("textarea").fill("deliberately wrong")
            page.get_by_role("button", name="Submit answer").click()
    page.get_by_role("button", name="Finish session").click()
    assert page.locator(".score").inner_text() == "0/100"
    result = page.url
    page.get_by_text("Read the session transcript").click()
    page.locator("details").get_by_text("deliberately wrong", exact=False).first.wait_for()
    page.get_by_role("link", name="View session history").click()
    page.locator(f'a[href="{result.removeprefix(base)}"]').click()
    page.get_by_text("PRACTICE SCORE", exact=True).wait_for()
    outsider = browser.new_page()
    outsider.goto(result)
    outsider.get_by_role("heading", name="Report unavailable").wait_for()
    page.set_viewport_size({"width":390, "height":844})
    for path in ["/", "/topics", "/history", "/settings", "/challenge"]:
        response = page.goto(base + path)
        assert response.ok and page.locator("h1").is_visible(), path
        assert page.evaluate("document.documentElement.scrollWidth <= innerWidth"), path
    page.get_by_text("Start challenge").last.click()
    page.get_by_role("button", name="Skip question").wait_for()
    assert not errors, errors
    print("Browser workflow, persistence, record isolation and mobile navigation passed.")
