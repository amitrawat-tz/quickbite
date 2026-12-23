---
name: QuickBite
description: A familiar food-ordering app in brown and cream, where the menu and the running order share one screen.
colors:
  cocoa: "#6f5849"
  cocoa-dark: "#57443a"
  taupe: "#a78b71"
  honey: "#e5bf89"
  cream: "#f6ebce"
  ink: "#2e231c"
  line: "#e8dcc3"
  card: "#ffffff"
  ok: "#1f6b3b"
  ok-bg: "#e2f0e2"
  bad: "#a3271f"
  bad-bg: "#fbe6e1"
  bad-dark: "#83201a"
  error-text: "#7c1d17"
  error-line: "#e3aaa1"
  disabled-bg: "#f3eee4"
  unavailable-bg: "#fcf8ee"
  closed-bg: "#ece5d9"
  preparing-bg: "#fbe9b7"
  delivery: "#1f4c66"
  delivery-bg: "#dde9f0"
  non-veg: "#8a3324"
typography:
  brand:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1.5rem"
    fontWeight: 800
    letterSpacing: "-0.03em"
  headline:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "2rem"
    fontWeight: 700
    lineHeight: 1.2
    letterSpacing: "-0.02em"
  title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1.25rem"
    fontWeight: 700
    lineHeight: 1.2
  dish-title:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1.125rem"
    fontWeight: 700
    lineHeight: 1.2
  subtitle:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1.0625rem"
    fontWeight: 600
    lineHeight: 1.2
  body:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
    lineHeight: 1.45
  label:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "1rem"
    fontWeight: 600
    lineHeight: 1.45
  hint:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 400
    lineHeight: 1.45
  badge:
    fontFamily: "Figtree, system-ui, sans-serif"
    fontSize: "0.875rem"
    fontWeight: 600
    lineHeight: 1.45
rounded:
  control: "8px"
  radius: "12px"
  pill: "999px"
spacing:
  control-gap: "0.5rem"
  grid-gap: "1rem"
  card-padding: "1.125rem"
  block-gap: "1.25rem"
  panel-padding: "1.5rem"
  page-gutter: "2rem"
  page-gutter-phone: "1rem"
components:
  button:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    typography: "{typography.label}"
    rounded: "{rounded.control}"
    padding: "0.5rem 0.875rem"
    height: "42px"
  button-hover:
    backgroundColor: "{colors.cream}"
  button-disabled:
    backgroundColor: "{colors.disabled-bg}"
    textColor: "{colors.cocoa}"
  button-primary:
    backgroundColor: "{colors.cocoa}"
    textColor: "{colors.card}"
    typography: "{typography.label}"
    rounded: "{rounded.control}"
    padding: "0.5rem 0.875rem"
    height: "42px"
  button-primary-hover:
    backgroundColor: "{colors.cocoa-dark}"
  button-primary-wide:
    backgroundColor: "{colors.cocoa}"
    textColor: "{colors.card}"
    rounded: "{rounded.control}"
    width: "100%"
    height: "48px"
  button-danger:
    backgroundColor: "{colors.bad}"
    textColor: "{colors.card}"
    rounded: "{rounded.control}"
    height: "42px"
  button-danger-hover:
    backgroundColor: "{colors.bad-dark}"
  button-link:
    textColor: "{colors.cocoa}"
    padding: "0 0.25rem"
  input:
    backgroundColor: "{colors.card}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "0.5rem 0.875rem"
    height: "42px"
  nav-link:
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "0.5rem 0.875rem"
  nav-link-active:
    backgroundColor: "{colors.honey}"
  segmented:
    backgroundColor: "{colors.card}"
    rounded: "{rounded.radius}"
    padding: "4px"
  segmented-selected:
    backgroundColor: "{colors.honey}"
  dish-card:
    backgroundColor: "{colors.card}"
    rounded: "{rounded.radius}"
    padding: "{spacing.card-padding}"
  panel:
    backgroundColor: "{colors.card}"
    rounded: "{rounded.radius}"
    padding: "{spacing.panel-padding}"
  cart-panel:
    backgroundColor: "{colors.card}"
    rounded: "{rounded.radius}"
    width: "360px"
  badge-open:
    backgroundColor: "{colors.ok-bg}"
    textColor: "{colors.ok}"
    typography: "{typography.badge}"
    rounded: "{rounded.pill}"
    padding: "0.2rem 0.7rem"
  badge-placed:
    backgroundColor: "{colors.honey}"
    textColor: "{colors.ink}"
    typography: "{typography.badge}"
    rounded: "{rounded.pill}"
    padding: "0.2rem 0.7rem"
  notice:
    backgroundColor: "{colors.honey}"
    textColor: "{colors.ink}"
    rounded: "{rounded.control}"
    padding: "0.75rem 1rem"
  error:
    backgroundColor: "{colors.bad-bg}"
    textColor: "{colors.error-text}"
    rounded: "{rounded.control}"
    padding: "0.75rem 1rem"
---

# Design System: QuickBite

## Overview

**Creative North Star: "The Order Counter"**

QuickBite looks and works like the food-ordering apps people already know. White cards sit on a cream page. The menu is on the left and the running order is on the right, like a counter where you point at a dish and see it added to the bill.

The owner's four browns and creams give the app its character. Everything else stays quiet: one typeface, thin lines, standard buttons, lists and checkboxes. The app must not look too decorative or too plain, and it must not use unfamiliar controls or need much scrolling.

There are no photos and no ratings, because the API has none. A dish card uses its name, vegetarian mark, category, description and price instead.

**Key Characteristics:**
- White cards and a white top bar on a cream page.
- Brown means "do this". Honey means "this is selected" or "this step is done".
- One typeface, Figtree, for everything.
- Flat surfaces with thin lines. Only things that float have a shadow.
- Customer and manager screens use the same parts.

## Colors

Warm browns and creams, with green, red and blue used only for meaning.

The CSS variables are in `:root` in `web/src/index.css`. The names here match them. Colours marked "direct value" are written straight in the rules and have no variable yet.

### Primary
- **Cocoa** (#6F5849, owner's colour): main buttons, links, the brand name, the count in the top bar, the focus outline, and quiet text such as hints, placeholders and table headings. White on cocoa has a contrast of 6.6:1. Cocoa on cream has 5.6:1.
- **Dark cocoa** (#57443A, added): main buttons on hover, and the text of the Closed badge.

### Secondary
- **Honey** (#E5BF89, owner's colour): the current page in the top bar, the selected side of a switch, finished steps, the Placed badge and notices. Text on honey is ink (8.8:1).

### Neutral
- **Cream** (#F6EBCE, owner's colour): the page background, and the hover background of white buttons and links in the top bar.
- **Taupe** (#A78B71, owner's colour): the border of inputs, buttons, steppers and switches, and the steps still to come. On white it has a contrast of 3.2:1, which is enough for a border but not for text.
- **Ink** (#2E231C, added): normal text, and the background of the toast. 12.9:1 on cream.
- **Line** (#E8DCC3, added): card borders, row dividers and loading blocks. It is decoration only, too pale to mark a control.
- **Card white** (#FFFFFF, added): cards, panels, tables, controls and the top bar.
- **Disabled** (#F3EEE4, added, direct value): background of disabled buttons.
- **Unavailable** (#FCF8EE, added, direct value): background of a sold-out dish card.
- **Closed** (#ECE5D9, added, direct value): background of the Closed badge.

### Status (all added for meaning and readability)
- **Success** (#1F6B3B on #E2F0E2): Open and Delivered badges. The same green draws the vegetarian mark.
- **Error** (#A3271F on #FBE6E1): Cancelled badge. The red alone fills the danger button, which turns #83201A on hover (direct value).
- **Error message** (#7C1D17 text and #E3AAA1 border on #FBE6E1, direct values): the error panel.
- **Preparing** (ink on #FBE9B7, direct value): Preparing badge.
- **Out for delivery** (#1F4C66 on #DDE9F0, direct values): Out for delivery badge.
- **Non-vegetarian** (#8A3324, direct value): the non-vegetarian mark.

### Named Rules
**The Four Colours Rule.** The owner's four colours carry the brand. Added colours are only for reading, dividing or giving a status. Never add another brand colour.

**The Brown Acts, Honey Marks Rule.** Cocoa fills things you press to move forward. Honey fills things that are selected, done or announced. A honey button always means "selected", never "press me".

**The Taupe Is Not Text Rule.** Taupe is for borders. Quiet text uses cocoa.

## Typography

**Font:** Figtree (with system-ui, sans-serif). It is a variable font, stored in `web/src/assets/fonts` and served by the app itself. Two files cover Latin letters and the rupee sign.

**Character:** round, friendly and easy to read. Size and weight do all the work; there is no second typeface.

### Hierarchy
- **Brand** (800, 1.5rem, -0.03em): the QuickBite name in the top bar. 1.375rem on phones.
- **Headline** (700, 2rem, 1.2, -0.02em): one `h1` for each page. 1.625rem on phones.
- **Title** (700, 1.25rem, 1.2): panel headings and restaurant names. The subtotal and total use the same size and weight.
- **Dish title** (700, 1.125rem, 1.2): dish names on the menu.
- **Subtitle** (600, 1.0625rem, 1.2): a heading inside a panel. Dish prices use the same size, in bold.
- **Body** (400, 1rem, 1.45): normal text. Dish descriptions and errors use 0.9375rem.
- **Label** (600, 1rem): form labels and buttons. Checkbox labels and top bar links use 500; the current link uses 600.
- **Hint** (400, 0.875rem, cocoa): short extra facts. Table headings are the same size at 600.
- **Badge** (600, 0.875rem): status badges.

### Named Rules
**The Lined-Up Numbers Rule.** Prices and quantities use figures of equal width (`tabular-nums`). In tables on wide screens they are right-aligned.

**The Sentence Case Rule.** Headings, buttons, badges and labels use sentence case: "Place order", "Out for delivery". No all-capitals.

## Layout

- **Page:** at most 1320px wide and centred, with 2rem at the sides (1rem on phones). The top bar uses the same width.
- **Top bar:** 64px high and fixed to the top while scrolling. On phones the links move to a second row.
- **Menu:** dishes in the space at the left, a 360px cart at the right, 2rem between them. The cart stays in view. Its list scrolls inside it, so Place order stays visible.
- **Cards:** the grid fits as many as it can, 1rem apart. Dish cards are at least 230px wide (three across on a wide screen); restaurant cards at least 290px.
- **Single-column pages:** an order is at most 820px wide, the cart page at most 600px.
- **Editing a dish:** a 340px form at the left, which stays in view, and the menu table at the right.
- **Spacing:** 0.5rem between close controls, 1rem between cards and form fields, 1.25rem between blocks, 1.5rem inside panels.

**Up to 1000px:** one column. The cart panel is replaced by a cart bar at the bottom of the menu, which opens the cart page.

**Up to 680px:** phone layout. Each table row becomes a stacked block with small labels where needed. Inputs keep 1rem text and stepper buttons grow to 40px by 42px.

### Named Rules
**The Order in View Rule.** On a menu, the running order is always on screen: the side panel when wide, the cart bar when narrow (once it holds a dish).

**The No Jump Rule.** Messages about adding a dish float at the bottom of the window. The dish buttons never move under the pointer.

## Elevation & Depth

The app is flat. White cards on cream with a 1px line give all the depth that is needed.

### Shadow Vocabulary
- **Floating** (`box-shadow: 0 6px 20px rgb(46 35 28 / 0.22)`): only the toast and the cart bar, because they sit on top of the page.

### Named Rules
**The Only Floaters Cast Shadows Rule.** A card, panel, table or button in the page has no shadow, also on hover. Something fixed above the page has the floating shadow.

## Shapes

- **Cards, panels, tables, the progress strip and switches:** 12px corners (`--radius`).
- **Buttons, inputs, steppers, top bar links, notices and errors:** 8px corners (`--control`).
- **Badges and the cart count:** full pills (999px).
- **Borders:** 1px line colour around surfaces, 1px taupe around controls.
- **Progress:** 30px circles. A dashed taupe line leads to a step still to come; a solid cocoa line leads to a finished one.
- **Icons:** one set of line icons in `web/src/components/Icon.tsx`, on a 24px grid with a 2px round stroke. They are shown at 16 to 20px, and 32px in the empty cart. They take the text colour.

## Components

### Buttons
Plain and solid, with a clear order of importance.
- **Shape:** 8px corners, at least 42px high, padding 0.5rem 0.875rem, weight 600.
- **Main** (`.primary`): cocoa with white text; dark cocoa on hover. Used for the next step: Add, Place order, Continue, Move to preparing.
- **Normal** (no class): white with a taupe border; cream on hover. Used for Apply, Search, Refresh, Cancel order.
- **Danger** (`.danger`): red with white text; darker red on hover. Used only for the final Cancel order in the cancel form.
- **Text button** (`.link`): cocoa, underlined, no box; ink on hover. Used for Switch user, Empty cart, Edit.
- **Wide** (`.wide`): full width, 48px high, for the one main action of a panel.
- **Disabled:** pale background (#F3EEE4), cocoa text, line border, "not allowed" cursor. The label or a tooltip gives the reason where there is one, for example "Sold out".
- **Focus:** every control shows a 3px cocoa outline, 2px away. In the toast it is honey.

### Inputs and filters
Standard browser controls, lightly styled.
- **Style:** white, taupe border, 8px corners, 42px high. Placeholder text is cocoa. Checkboxes are cocoa when ticked.
- **Forms:** the label sits above the field, with 1rem between fields.
- **Filters:** one row that wraps, above the list. Drop-down lists, checkboxes and short fields only. Selects apply at once; typed fields have an Apply or Search button.

### Switch (`.segmented`)
Two choices side by side in one 12px box. The selected one is honey. Used for "I have an account / Sign up" and "Incoming orders / Menu".

### Top bar
White, with a thin line below. The brand name is at the left, then the links, then the person's name and Switch user at the right. The current page is honey. The cart link shows the number of items in a cocoa pill.

### Cards
White, 1px line, 12px corners, padding 1.125rem.
- **Restaurant card:** the whole card is a link. Its border turns cocoa on hover. It shows name, Open or Closed badge, city and joining date.
- **Dish card:** vegetarian mark and name, category, description, then price and Add at the bottom, so buttons line up across a row. After Add, the stepper takes its place. A sold-out dish gets a paler card, cocoa text and a disabled "Sold out" button.

### Cart panel (signature)
The running order: restaurant name, one row for each dish with a stepper and line price, then subtotal, a note about the delivery fee and a wide Place order button. Errors from the API appear just above the button. The same panel is used on the menu and on the cart page. When it is empty it shows a bag icon and one sentence of help.

### Stepper (signature)
Minus, number and plus in one taupe box. Minus at 1 removes the dish. Plus stops at 10 and says why.

### Badges
Pills with a soft background and dark text. Each status has its own colour, and the words are always there too.

### Vegetarian mark (signature)
The mark used on Indian menus: a green square with a dot for vegetarian, a red-brown square with a triangle for not. It stands before the dish name on the menu, in the cart and in the manager's menu table. It has a text label for screen readers.

### Progress strip
Four steps in a white strip: Placed, Preparing, Out for delivery, Delivered. Finished steps have a honey circle with a tick. The current step is bold. A cancelled order shows a notice with the reason instead.

### Tables
White, 12px corners, thin row lines, small cocoa headings. Used for orders, order lines and the manager's menu.

### Messages
- **Notice:** honey box. For things that worked and things to know.
- **Error:** pale red box with a warning icon. It shows the API's status code, title, detail, field errors and problem dishes.
- **Toast and cart bar:** both float at the bottom of the menu. The toast is ink with white text and can be closed. The cart bar is cocoa and shows on narrow screens only.

### Loading and motion
First load shows three pulsing blocks. Later loads keep the old content at 60% strength until the new answer arrives. Colour, border and opacity changes take 0.15s; nothing slides or bounces. All motion is off when the user asks for reduced motion.

## Do's and Don'ts

### Do:
- **Do** use cocoa (#6F5849) for the main action and honey (#E5BF89) for what is selected or done.
- **Do** put content on white cards with a 1px line (#E8DCC3) and 12px corners.
- **Do** use cocoa for quiet text on white and cream.
- **Do** use the vegetarian mark before a dish name instead of a photo.
- **Do** show the API's own error text, close to the button that caused it.
- **Do** write the status in words on every badge.
- **Do** keep controls at least 42px high for main actions, and keep the 3px focus outline.
- **Do** build customer and manager screens from the same parts.

### Don't:
- **Don't** add photos, ratings, delivery times or any other data that the API does not give.
- **Don't** add another brand colour. Green, red and blue are only for status and the vegetarian mark.
- **Don't** use taupe (#A78B71) for text.
- **Don't** put a shadow on cards, panels or buttons that sit in the page.
- **Don't** show story numbers such as US-09 on screen.
- **Don't** replace standard lists, checkboxes and buttons with unusual controls.
- **Don't** show messages in a way that moves the dish buttons.
