---
version: 1
slug: "web-src-app-tsx"
primary_target: "web/src/App.tsx"
related_targets: []
---

# QuickBite web app

Mode: operate. Scope: all seven screens in `web/`. Audience and job: see PRODUCT.md.
Answers: switching between customer and manager stays as it is; story numbers are removed from the screens; the result
must not be too decorative, too plain, use unfamiliar controls or need much scrolling. Quality bar: Swiggy.

## Direction contract

- **THESIS:** The familiar food-ordering app, done properly: the menu and the running order share one screen, so an order
  is built and placed without leaving it. Refuses the bare admin-template look and invented photos or ratings.
- **OWN-WORLD:** Owner's palette, pinned: cocoa #6F5849 for actions, taupe #A78B71 for control outlines, honey #E5BF89
  for selection and progress, cream #F6EBCE as the ground. White cards and top bar. Figtree throughout.
- **STORY:** The reviewer sees who is acting, what they can do next, and why a refused action was refused.
- **FIRST VIEWPORT:** White top bar; restaurant name and filters; three-column dish cards at left; sticky 360px order
  panel at right with lines, subtotal and a full-width Place order button.
- **FORM:** Category standard, chosen by the owner on the decision page in round 2. seed:5dc27311b65a243c
- **FINISH:** "unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance"
