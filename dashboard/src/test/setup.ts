import { cleanup } from "@testing-library/react";
import { afterEach } from "vitest";
import "@testing-library/jest-dom/vitest";

// Testing Library's auto-cleanup only self-registers when it detects
// Vitest's globals; this project imports describe/it/expect explicitly
// instead, so cleanup is wired up by hand here.
afterEach(() => {
  cleanup();
});
