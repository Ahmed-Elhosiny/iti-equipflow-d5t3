---
title: MR-2026-038 M-101 Winding Earth Fault Report
type: MaintenanceReport
equipment: M-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-038 M-101 Winding Earth Fault Report

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-038, revision 1.0, issued 2026-05-19. Investigation into the earth fault on the Line-1 conveyor drive motor M-101 that stopped CV-101 on 2026-05-11, and the motor that was saved by drying out instead of being rewound. Prepared by the plant electrician, reviewed by the plant engineer.

## 1. Summary

M-101, the 45 kW TEFC motor that drives CV-101, tripped its breaker 3B-14 on earth fault on 2026-05-11 at 05:52, 40 minutes into the shift and about 6 hours after a wash-down of the conveyor area. Insulation resistance measured 0.8 MOhm to earth on one phase, against the 100 MOhm a dry motor should read.

The motor was not rewound. It was removed, stripped of its covers, dried with warm air for 14 hours, and its insulation resistance recovered to 180 MOhm with a polarization index of 2.4. The motor was returned to service on 2026-05-14 and has run 1 240 hours since with no further earth fault.

The cause was water ingress through the terminal box. The gland plate gasket was missing and the cover screws were not all fitted, so wash-down water ran down the cable and into the terminal box and from there into the winding overhang. The gasket had been missing since the previous cable termination work on 2026-02-03, which was recorded as complete.

## 2. Asset History and Background

| Item | Detail |
| Equipment | M-101, three phase squirrel cage induction motor, 45 kW |
| Nameplate | 400 V, 81 A, 1480 rpm, 4 pole, IE3, IP55, frame 225M |
| Bearings | SKF 6311 C3 drive end, SKF 6309 C3 non-drive end |
| Insulation class | F, PTC thermistors in the stator |
| Protection | MPCB at breaker 3B-14, 85 A, class 10 |
| Insulation resistance, dry | above 100 MOhm at 500 V |
| Polarization index, dry | above 2.0 |
| Last insulation test | 2025-11-20, 240 MOhm, PI 2.8 |
| Running hours at report | 39 450 h |

The motor was last washed down with the conveyor as part of the weekly hygiene clean. The area is washed with a low pressure hose, not a jet, and the motor is rated IP55, which is adequate for that duty provided the terminal box is sealed.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-02-03 | 11:00 | Cable termination work on M-101, terminal box opened, one cable re-terminated. Work order closed the same day |
| 2026-05-10 | 23:30 | Conveyor area washed down as part of the night hygiene clean. Motor washed with the conveyor running |
| 2026-05-11 | 05:52 | Breaker 3B-14 trips on earth fault during a loaded start. Conveyor stops, line down |
| 2026-05-11 | 06:40 | Electrician attends. Motor isolated at 3B-14 under LOTO-001. Insulation test: 0.8 MOhm on phase U, 145 MOhm on V, 160 MOhm on W |
| 2026-05-11 | 07:15 | Terminal box opened. Water found inside the box, about 30 ml. Gland plate gasket missing, two of four cover screws missing |
| 2026-05-11 | 09:00 | Motor removed from the conveyor, taken to the workshop. Decision taken to dry rather than rewind |
| 2026-05-11 | 13:00 | Motor stripped of the fan cover, the terminal box cover and the bearing covers. Warm air drying started at 70 C |
| 2026-05-12 | 08:00 | Insulation test after 19 hours: 92 MOhm on phase U. Drying continued |
| 2026-05-12 | 16:00 | Insulation test: 140 MOhm. Polarization index measured 2.2 |
| 2026-05-13 | 09:00 | Drying completed, 36 hours total. Insulation resistance 180 MOhm, PI 2.4, phase balance within 2 percent |
| 2026-05-13 | 15:00 | Motor reassembled with a new gland plate gasket and four new cover screws. Terminal nuts torqued to 12 Nm |
| 2026-05-14 | 08:30 | Motor refitted, aligned, coupled. Solo run 1 hour, vibration 1.9 mm/s rms, current 62 A unloaded |
| 2026-05-14 | 14:00 | Conveyor returned to service under load. Current 74 A at full load, winding temperature 108 C after 4 hours |
| 2026-05-19 | 09:00 | Report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Water in the terminal box | About 30 ml of water in the terminal box on opening, 2026-05-11. Water tracks visible down the cable and across the terminal block |
| Gland plate gasket missing | Gland plate removed and the gasket seat found clean and dry, no gasket present. Work order from 2026-02-03 records the termination as complete with no note about the gasket |
| Cover screws missing | Two of the four terminal box cover screws absent, the remaining two not tight |
| Insulation resistance recovered with drying | 0.8 MOhm before drying, 180 MOhm after 36 hours at 70 C, with the winding at ambient on the final test |
| Polarization index confirms moisture, not damage | PI 2.4 after drying. A winding with damaged insulation does not recover its PI |
| No winding damage | Winding resistance balanced within 2 percent between phases, no discolouration, no burning smell, no evidence of a flashover at the end windings |
| Motor current normal after repair | 74 A at full load against 81 A nameplate, all three phases within 3 A |

A motor that reads 0.8 MOhm after a wash-down and recovers to 180 MOhm after drying has moisture in the winding, not a failed winding. The distinction matters: rewinding a healthy motor costs about 12 times what drying costs, and the plant has one spare motor, so a rewind would have meant a 6 week lead time on a replacement.

## 5. Root Cause Analysis

Why did the motor trip? The winding insulation to earth broke down.

Why did the insulation break down? Water was in the winding overhang, and water plus a 400 V winding is a conductive path.

Why was water in the winding? Water entered the terminal box during wash-down and ran down the winding leads into the overhang.

Why did water enter the terminal box? The gland plate gasket was missing and the cover was not fully screwed down, so the box was not IP55.

Why was the box left unsealed? The cable termination work on 2026-02-03 was closed without refitting the gland plate gasket and without checking the cover screws. The work order had no closing check for the enclosure seal.

Root cause: the terminal box was left unsealed after cable work, and no post-work check confirmed the IP55 enclosure was restored. The wash-down was the trigger, not the cause: the box had been open to water for 14 weeks before it filled.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Motor isolated at 3B-14 under LOTO-001 before any work | 2026-05-11 | Complete |
| Motor removed and dried at 70 C for 36 hours to 180 MOhm | 2026-05-13 | Complete |
| New gland plate gasket fitted, four new cover screws, gasket seated and cover torqued | 2026-05-13 | Complete |
| Terminal nuts re-torqued to 12 Nm | 2026-05-13 | Complete |
| Insulation resistance and polarization index recorded on the work order | 2026-05-13 | Complete |
| Motor refitted, aligned to 0.05 mm offset, solo run and loaded run recorded | 2026-05-14 | Complete |
| Gland plate gaskets for the 225 frame motor added to the store stock | 2026-05-15 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Add an enclosure seal check to the electrical work order close out: gasket present, cover screws fitted, gland tight, IP rating restored | Maintenance planning | 2026-06-30 |
| Add insulation resistance testing after any wash-down of a motor over 30 kW, recorded on the shift log | Production supervisor | 2026-06-15 |
| Brief the wash-down team: no direct spray at a terminal box, motor covers closed before washing, spray from below the motor centreline | Production supervisor | 2026-06-15 |
| Review every motor terminal box on Line-1 for a missing gasket, as a one-off survey | Plant electrician | 2026-07-31 |
| Add insulation resistance and PI to the annual PM for every motor above 30 kW | Maintenance planning | 2026-07-31 |
| Hold one spare 45 kW motor of the same frame at the plant, per SPR-100 category A | Maintenance planning | 2026-09-30 |

The enclosure seal check is the action that prevents the repeat. The drying procedure worked, and it is now written into the motor maintenance guide as the first response to a low insulation reading after wash-down, provided the winding resistance stays balanced and there is no burning evidence.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Gland plate gasket and cover screws | 1 set | 45 |
| Drying, 36 hours in the workshop oven | 1 | 380 |
| Labour, removal, drying, refit and alignment | 22 h | 1,760 |
| Labour, electrical testing | 6 h | 480 |
| Production downtime, CV-101 stopped | 56 h | 168,000 |
| Total | - | 170,665 |

The cost of the missing gasket is 45. The cost of the missing check is 170,665, most of it production. The motor has been on the monthly vibration route since the repair and the insulation resistance is tested at every annual PM. The next reportable event is a repeat low insulation reading on any Line-1 motor, which would reopen this report.
