---
title: MR-2026-027 E-101 Gasket Leak and Fouling Report
type: MaintenanceReport
equipment: E-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-027 E-101 Gasket Leak and Fouling Report

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-027, revision 1.0, issued 2026-10-08. Investigation into an external gasket leak on E-101 discovered on 2026-09-30, and the fouling that was found when the pack was opened. Prepared by the Line-1 maintenance engineer, reviewed by the plant engineer.

## 1. Summary

E-101, the Line-1 plate heat exchanger, developed a drip at the plate edge on the process side during the night of 2026-09-29. The leak was small, about 2 drops per minute, and it did not affect the process. When the pack was opened on 2026-10-01 the gaskets were found hardened and compressed into the grooves, the plate pack measured 611 mm against a build dimension of 638 mm, and both sides of the pack carried a scale layer.

The leak and the fouling have different causes. The gasket failure came from over-tightening: the pack had been tightened 27 mm beyond its build dimension at some point in its life, which crushed the NBR gaskets into the grooves and left them with no elasticity to follow the thermal cycle. The fouling came from the cooling water: the same suspended solids that blocked the P-101 seal flush orifice and caused the P-101 seal failures settled on the water side plates.

Both causes are addressed. The pack was rebuilt with a new gasket set at 638 mm, the water side was chemically cleaned, and the pack dimension is now a recorded value on every PM visit rather than a torque number.

## 2. Asset History and Background

| Item | Detail |
| Equipment | E-101, OEM model TP-60-N, gasketed plate heat exchanger |
| Plates | 60 heat transfer plates plus 2 end plates, 316L, 0.5 mm |
| Gaskets | NBR, clipped, replaced 2021-06-12 |
| Design | 10 bar gauge, 95 C, both sides |
| Duty | 830 kW, water side 120 m3/h at 32 to 38 C, process side 65 m3/h at 45 to 34 C |
| Build plate pack dimension | 638 mm plus 2, minus 0 |
| Maximum permitted dimension | 655 mm |
| Last pack opening | 2021-06-12, gasket set replacement |
| Running hours at report | 38 700 h |

The exchanger is protected against overpressure by the P-101 discharge pressure of 6.4 bar, well below its 10 bar rating. There is no relief valve on either side: the design case is that neither side can be isolated and heated above its rating, which is why the operating procedure forbids running with one side isolated for more than 8 hours.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-08-01 | 14:05 | Water side pressure drop recorded at 0.71 bar against a 0.38 bar clean value. Fouling alarm raised, cleaning deferred to the next planned stop |
| 2026-08-14 | 10:00 | Water side cleaned in place with 3 percent inhibited sulphamic acid at 40 C for 60 minutes. Pressure drop restored to 0.41 bar |
| 2026-09-12 | 08:30 | Process outlet temperature 36.4 C against a 34 C target. FT-101 reading 120 m3/h, FV-101 at 84 percent open |
| 2026-09-26 | 07:00 | Water side pressure drop 0.79 bar. Second fouling event in eight weeks |
| 2026-09-29 | 23:40 | Night operator reports a drip at the plate edge on the process side, about 2 drops per minute. Noticed by a wet patch on the frame insulation |
| 2026-09-30 | 06:15 | Pack inspected externally: drip at plate 22 of 60, lower edge. Pump P-101 left running, process side monitored hourly |
| 2026-10-01 | 07:00 | Line stopped for the planned weekend shutdown. E-101 isolated, water side drained, process side blocked and drained |
| 2026-10-01 | 10:30 | Pack opened. Plate pack dimension measured at all four corners: 611, 612, 611, 613 mm |
| 2026-10-01 | 13:00 | Gaskets inspected: hardened, compressed into the grooves, no elasticity, cracking at the port bridges on four plates |
| 2026-10-02 | 09:00 | Plates cleaned, inspected against a light. Two plates with pinholes at the port lip replaced |
| 2026-10-03 | 15:00 | Pack rebuilt with a new full gasket set, dimension set to 638 mm at all four corners, tie bolts to 300 Nm |
| 2026-10-03 | 17:30 | Water side pressure tested at 13 bar for 30 minutes, process side tested separately. No leak |
| 2026-10-04 | 11:00 | Exchanger returned to service with the line start. Process outlet 34.1 C at 120 m3/h, water side pressure drop 0.40 bar |
| 2026-10-08 | 09:00 | Report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Pack over-compressed by 27 mm | Measured 611 to 613 mm at four corners against the 638 mm build dimension, before any tightening on 2026-10-01 |
| Gaskets crushed and hardened | Gaskets sat below the groove face, no rebound when released, cracking at the port bridges on four plates |
| No record of the tightening | The last work order, 2021-06-12, records the tie bolt torque (300 Nm) but not the pack dimension. The over-tightening happened at some point in the five years since, and cannot be dated from the records |
| Water side fouled | Scale layer 0.2 to 0.4 mm on the water side plates, white and crystalline, consistent with calcium carbonate |
| Process side lightly fouled | Thin organic film on the process side, no scale |
| Two plates holed at the port lip | Pinholes found on plates 14 and 41 during the light test. Cause not established, erosion at the port lip is the most likely |
| Circuit solids unchanged since the August sample | Sump sample 2026-09-26: 630 mg/l suspended solids |

The leak itself was at plate 22, and the gasket at that plate was one of the four with a cracked port bridge. A cracked bridge passes fluid from the port channel to the plate edge, which is exactly the path the drip followed.

## 5. Root Cause Analysis

For the leak:

Why did the gasket leak? The gasket had no elasticity left to follow the thermal cycle, so the seal opened when the pack cooled.

Why did the gasket lose its elasticity? It was compressed 27 mm beyond its build dimension and held there, so the NBR took a permanent set.

Why was the pack over-compressed? The maintenance practice was to tighten the tie bolts to 300 Nm whenever a weep appeared, and the pack dimension was not measured or recorded. Over five years of small adjustments the pack closed 27 mm.

Why was the dimension not controlled? The equipment manual specifies a dimension, but the PM task and the work order template asked only for a torque. The technician did what the paperwork asked.

Root cause: the pack dimension was not a controlled value. The tightening instruction in the PM and the work order asked for a torque, which on a gasketed plate exchanger is the wrong control, and the pack closed progressively until the gaskets failed.

For the fouling:

Root cause: the cooling water circuit carries 620 to 640 mg/l of suspended solids, above the 500 mg/l limit in the equipment manual, and E-101 has no filtration upstream. The same solids blocked the P-101 flush orifice and caused three seal failures on the same pump. The two investigations share one circuit cause and are being managed as one water quality issue.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Water side chemically cleaned, 3 percent inhibited sulphamic acid, 60 minutes at 40 C | 2026-08-14 and 2026-10-02 | Complete |
| Pack rebuilt with a full new gasket set, dimension 638 mm at four corners | 2026-10-03 | Complete |
| Two plates replaced for port lip pinholes | 2026-10-02 | Complete |
| Tie bolts torqued to 300 Nm in three passes, diagonal pairs | 2026-10-03 | Complete |
| Both sides pressure tested separately at 13 bar for 30 minutes | 2026-10-03 | Complete |
| Pack dimension added to the work order template as a mandatory recorded value | 2026-10-06 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Rewrite the E-101 PM task: measure and record the pack dimension at all four corners, no tightening without a dimension reading, maximum 655 mm | Maintenance planning | 2026-11-30 |
| Add the E-101 water side pressure drop to the weekly operator round, alarm at 0.60 bar | Production supervisor | 2026-11-15 |
| Fit a 200 micron strainer on the E-101 water side inlet, with a differential gauge | Plant engineer | 2027-01-31 |
| Include the plate light test and the port lip inspection in the 8000 hour PM | Maintenance planning | 2026-12-31 |
| Water quality improvement plan for the Line-1 cooling water circuit, target suspended solids below 200 mg/l | EHS manager | 2027-01-31 |
| Review the gasket material for the water side: NBR is correct for 38 C water, confirm no chlorine above 1 ppm in the circuit | Plant engineer | 2026-12-31 |

The pack dimension action is the one that prevents a repeat. The strainer and the weekly pressure drop reading give warning of the fouling, but the gasket failure is a slow, invisible process and only the dimension catches it.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Full gasket set, 60 plates | 1 | 3,400 |
| Heat transfer plates | 2 | 1,180 |
| Chemical cleaning, two events | 2 | 1,600 |
| Labour, pack rebuild and cleaning | 34 h | 2,720 |
| Production downtime, inside the planned shutdown | 0 h additional | 0 |
| Total | - | 8,900 |

The leak was found before the planned shutdown and repaired inside it, so there was no unplanned production loss. The exchanger is monitored on the weekly operator round for the water side pressure drop, and the pack dimension will be measured at every PM visit from now on. The next full gasket set replacement is planned at 8000 hours or 5 years, whichever comes first, and the date is now recorded in the CMMS against the asset.
