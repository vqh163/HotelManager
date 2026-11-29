# Grand Horizon Hotel — Master UI/UX Design System

> Generated using UI/UX Pro Max Hospitality Design Intelligence (Row #38: Hotel/Hospitality — Luxury Navy & Warm Gold Service Palette, Liquid Glass + Minimalism & Swiss Style + Soft UI Evolution).

## 1. Brand Identity & Color System

| Role | Light Mode Token | Hex (Light) | Dark Mode Hex | Usage |
| :--- | :--- | :--- | :--- | :--- |
| **Brand Navy (Deep)** | `--gh-navy-900` | `#0B1E42` | `#071022` | Staff sidebar gradient, luxury hero/footer depth, primary headings |
| **Brand Sapphire (Primary)** | `--gh-accent` | `#1D4ED8` | `#3B82F6` | Primary CTAs, active nav pills, focus rings, interactive links |
| **Brand Sapphire Hover** | `--gh-accent-hover` | `#1E3A8A` | `#60A5FA` | Primary hover states, active borders |
| **Horizon Gold (Accent)** | `--gh-gold` | `#D49B1A` | `#F5C443` | Gold brand trims, VIP badges, active nav bar indicator, booking CTAs |
| **Rich Gold (White Text)** | `--gh-gold-deep` | `#B7790A` | `#D99B16` | Gold CTA buttons carrying white text (WCAG AA compliant) |
| **Canvas Background** | `--gh-canvas-bg` | `#F2F6FC` | `#071022` | Main app background behind cards |
| **Surface 1 (Cards/Modals)** | `--gh-surface-1` | `#FFFFFF` | `#0E1B34` | Cards, data tables, modals, popovers |
| **Surface 2 (Wells/Headers)** | `--gh-surface-2` | `#F7FAFF` | `#152544` | Table headers, soft containers, form inputs |
| **Hairline Border** | `--gh-border` | `#DCE6F5` | `#21375F` | Card edges, table rows, subtle dividers |
| **Semantic Success** | `--gh-success` | `#059669` | `#34D399` | Available rooms/tables, Paid invoices, Check-in confirmed |
| **Semantic Warning** | `--gh-warning` | `#D97706` | `#FBBF24` | Cleaning/Pending, Low stock, Unconfirmed handover |
| **Semantic Danger** | `--gh-danger` | `#DC2626` | `#F87171` | Occupied/Dirty/Overdue, Urgent tickets, Canceled |
| **Semantic Info** | `--gh-info` | `#0284C7` | `#38BDF8` | Reserved, In-progress, Informational alerts |
| **Semantic VIP / Royal** | `--gh-indigo` | `#4F46E5` | `#A5B4FC` | Executive reports, Diamond/VIP indicators |

## 2. Typography

- **UI & Body Font**: `Plus Jakarta Sans` (`400`, `500`, `600`, `700`, `800`) — full Vietnamese diacritic support, geometric hospitality clarity.
- **Display / Editorial Font** (Landing Page headings): `Playfair Display` (`600`, `700`).
- **Numeric Figures**: `font-variant-numeric: tabular-nums` enforced globally on tables, KPI cards, prices, timers, and invoices.

## 3. Elevation, Radius & Motion

- **Radius Scale**: Inputs/Buttons `10px`, Cards `14px–16px`, Modals `18px`, Pills `999px`.
- **Elevation**: Layered sapphire-tinted shadows (`rgba(11, 30, 66, 0.05)`) rather than muddy gray shadows.
- **Motion**: `cubic-bezier(0.22, 1, 0.36, 1)` (`160ms–220ms`), honoring `@media (prefers-reduced-motion: reduce)`.
- **Accessibility**: Minimum `4.5:1` contrast for all normal text in both Light & Dark modes, visible `3px` sapphire focus rings, and non-color icons alongside every status color.
