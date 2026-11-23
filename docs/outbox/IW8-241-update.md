# IW8-241: Build add-on purchase UI

Sprint: Sprint 12
Outcome: DONE

Add-on purchase UI successfully completed and verified. AddOnService integrates getAvailableAddOns query and purchaseAddOn mutation using Apollo GraphQL. Component supports reactive selection, purchase handling, dynamic entitlement balance updates, and mobile responsiveness.

```json
{
  "story_id": "IW8-241",
  "outcome": "DONE",
  "summary": "Build add-on purchase UI verified and ready. Integrated AddOnService with Apollo GraphQL, implemented responsive AddOnPurchaseComponent, wired route in employer.routes.ts, and verified with 7 unit tests.",
  "files_changed": [
    "src/web/src/app/features/employer/build-add-on-purchase-ui/add-on.service.ts",
    "src/web/src/app/features/employer/build-add-on-purchase-ui/build-add-on-purchase-ui.component.html",
    "src/web/src/app/features/employer/build-add-on-purchase-ui/build-add-on-purchase-ui.component.scss",
    "src/web/src/app/features/employer/build-add-on-purchase-ui/build-add-on-purchase-ui.component.spec.ts",
    "src/web/src/app/features/employer/build-add-on-purchase-ui/build-add-on-purchase-ui.component.ts",
    "src/web/src/app/features/employer/build-add-on-purchase-ui/entitlement.service.ts",
    "src/web/src/app/features/employer/employer.routes.ts"
  ],
  "verification": [
    "cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['npm', 'run', 'lint']; exit=0; ACs=['AC2', 'AC5']",
    "cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['npx', 'ng', 'test', '--watch=false', '--include=**/build-add-on-purchase-ui/*.spec.ts']; exit=0; 7 passed; ACs=['AC1', 'AC3', 'AC4', 'AC6', 'AC7']",
    "cwd=C:\\Projects\\IndiaWorks\\src\\web; argv=['npm', 'run', 'build']; exit=0; ACs=['AC2', 'AC6', 'AC7']"
  ],
  "known_gaps": [],
  "blocker": null,
  "notes": [
    "Host-verified completion with full test pass and bundle build."
  ],
  "obsidian_status": "OUTBOX",
  "graphify_status": "OUTBOX",
  "no_source_changes_required": false
}
```
