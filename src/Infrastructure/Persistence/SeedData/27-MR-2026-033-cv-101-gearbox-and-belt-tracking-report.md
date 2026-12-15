---
title: MR-2026-033 CV-101 Gearbox Overheating and Belt Tracking Report
type: MaintenanceReport
equipment: CV-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-033 CV-101 Gearbox Overheating and Belt Tracking Report

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-033, revision 1.0, issued 2026-07-21. Investigation into belt mistracking and a hot gearbox on CV-101 following the replacement of the shaft mounted gearbox on 2026-06-27. Prepared by the Line-1 maintenance engineer, reviewed by the plant engineer.

## 1. Summary

CV-101, the Line-1 troughed belt conveyor, mistracked towards the drive side for three weeks after the gearbox replacement on 2026-06-27, and the new gearbox ran at 92 C against a 90 C alarm within two shifts of being fitted.

The two problems had one cause between them and one separate cause. The head pulley was left 6 mm out of square when the gearbox was refitted, which pulled the belt to the drive side. The gearbox was filled with the wrong oil: ISO VG 320 instead of the specified ISO VG 220, taken from a drum in the store that was labelled 220 but had been decanted from a 320 delivery. The heavier oil raised the oil temperature by 11 C at the same load.

The belt tracking was corrected in three adjustments over two days and has held since. The gearbox was drained and refilled with the correct oil on 2026-07-08 and now runs at 78 to 81 C. The store labelling issue is the finding with the widest consequence and is being handled separately.

## 2. Asset History and Background

| Item | Detail |
| Equipment | CV-101, 24 m troughed belt conveyor, 800 mm belt |
| Drive | Shaft mounted gearbox at the head end, driven by M-101, 45 kW |
| Gearbox oil | ISO VG 220 mineral gear oil, 6 litres |
| Belt | EP 400/3, 4 mm top cover, 1.5 mm bottom cover |
| Belt speed | 1.6 m/s |
| Take-up | Screw, 300 mm travel |
| Head pulley | 500 mm diameter, lagged |
| Tail pulley | 400 mm diameter, plain |
| Gearbox fitted | 2026-06-27, replacement after bearing failure in the original unit |
| Running hours since replacement | 720 h at report |

The original gearbox failed on 2026-06-24 with a failed output bearing after 41 000 hours. The replacement was a like for like OEM unit, supplied without oil, filled on site.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-06-24 | 11:20 | Original gearbox fails, output bearing noise and 108 C oil temperature. Conveyor stopped, line down |
| 2026-06-25 | 09:00 | Spare gearbox taken from stores, OEM unit, dry |
| 2026-06-27 | 14:00 | Replacement gearbox fitted, filled with 6 litres from the store drum marked ISO VG 220 |
| 2026-06-27 | 18:30 | Conveyor run empty for 30 minutes. Belt begins to move towards the drive side at the head pulley |
| 2026-06-28 | 07:10 | Belt edge contacting the skirt board at the head end. Operator reports rubber dust under the head pulley |
| 2026-06-28 | 08:00 | Head pulley bearing adjusted 2 mm on the drive side |
| 2026-06-28 | 14:00 | Gearbox oil temperature 92 C at 60 percent load, ambient 34 C. Alarm at 90 C |
| 2026-06-29 | 09:30 | Belt still 15 mm off centre at the head pulley. Second adjustment, 2 mm, one full belt revolution between adjustments |
| 2026-06-30 | 10:00 | Third adjustment, 2 mm. Belt centred within 5 mm over two revolutions |
| 2026-07-02 | 08:00 | Gearbox oil sampled: viscosity at 40 C is 335 cSt. The ISO VG 220 band is 198 to 242 cSt at 40 C, and the ISO VG 320 band is 288 to 352 cSt. The sample sits in the VG 320 band, not the VG 220 band |
| 2026-07-03 | 09:00 | Store investigation: drum labelled ISO VG 220 found to contain oil decanted from a VG 320 delivery on 2026-05-30. Two other drums in the same bay affected |
| 2026-07-08 | 10:00 | Gearbox drained, flushed with 6 litres of correct oil, refilled with ISO VG 220. Oil temperature 79 C at 60 percent load |
| 2026-07-14 | 11:00 | Vibration route: gearbox input 2.1 mm/s rms, output 2.4 mm/s rms, both in zone B |
| 2026-07-21 | 09:00 | Report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Head pulley 6 mm out of square | Measured from the pulley face to the frame reference on both sides after the third adjustment. The gearbox replacement had disturbed the drive side bearing housing and it was not re-squared |
| Belt tracking corrected in 2 mm steps | Three adjustments of 2 mm, one full revolution apart, brought the belt to within 5 mm of centre |
| Gearbox oil viscosity in the VG 320 band | Sample 2026-07-02: 335 cSt at 40 C. Correct VG 220 range is 198 to 242 cSt at 40 C. The measured value is outside the VG 220 band by 40 percent |
| Store drum mislabelled | Drum marked ISO VG 220 contained oil from a VG 320 delivery decanted on 2026-05-30. Two further drums in the same bay had the same fault |
| Oil temperature returned to normal with the correct oil | 92 C on VG 320, 79 C on VG 220, same load, same ambient within 2 C |
| No gearbox damage from the wrong oil | Oil sample showed iron 38 ppm and no varnish. 720 hours on the heavier oil did not damage the gear set |
| Belt splice sound | Splice inspected 2026-07-01, clips tight, no pulled clips, no separation |

## 5. Root Cause Analysis

For the belt mistracking:

Why did the belt move to the drive side? The head pulley was not square to the belt centre line.

Why was the head pulley out of square? The gearbox replacement required the drive side bearing housing to be removed, and it was refitted without a squareness check against the frame string line.

Why was there no squareness check? The gearbox replacement was treated as a component swap, not as an alignment task. The work order had no alignment step, and the conveyor manual's alignment check is written for a tracking fault, not for a gearbox change.

Root cause: the gearbox replacement work order did not include a head pulley squareness check, so a 6 mm error was built in and only found by the belt.

For the gearbox temperature:

Why was the gearbox hot? The oil was too viscous for the duty, so the churning losses and the oil film friction were higher.

Why was the oil too viscous? The drum was labelled ISO VG 220 but contained ISO VG 320.

Why was the drum mislabelled? Oil was decanted from a delivery into an empty drum that had previously held VG 220, and the drum was not re-labelled. The store has no procedure for decanting and no requirement to re-label.

Root cause: the store decanting practice allowed a drum to be refilled and left with the old label. The conveyor and the gearbox are the victims, not the cause.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Head pulley squared to the frame within 1 mm, bearing housings locked | 2026-06-30 | Complete |
| Belt tracking confirmed within 5 mm of centre over two revolutions | 2026-06-30 | Complete |
| Gearbox drained, flushed and refilled with ISO VG 220 | 2026-07-08 | Complete |
| Oil sample taken and viscosity confirmed in the VG 220 band | 2026-07-10 | Complete |
| Three mislabelled drums in the store quarantined and re-labelled with the correct grade | 2026-07-03 | Complete |
| Vibration route repeated after the repair | 2026-07-14 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Add a head pulley squareness check and a belt tracking run to the gearbox replacement work order template | Maintenance planning | 2026-08-31 |
| Store procedure for decanting: no drum is refilled, decanting is done only into a new drum with a printed label, and the drum is signed | Stores supervisor | 2026-08-15 |
| Colour code lubricant drums by grade and stencil the grade on the drum end as well as the side | Stores supervisor | 2026-08-31 |
| Add a viscosity check to the first oil sample after any gearbox fill | Maintenance planning | 2026-09-30 |
| Review the oil store for other grades filled from bulk: hydraulic ISO VG 46 and compressor oil | Stores supervisor | 2026-08-31 |
| Add the take-up position to the weekly conveyor check, flag below 50 mm or above 250 mm of the 300 mm travel | Production supervisor | 2026-08-31 |

The decanting procedure is the action with the widest reach. The same practice could have put the wrong oil into M-101's bearings, into the CT-101 fan gearbox or into the compressor, and only the CV-101 gearbox gave a temperature signal quickly enough to be caught.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Gearbox, replacement unit | 1 | 14,800 |
| Oil, VG 320 charge discarded | 6 litres | 210 |
| Oil, VG 220 charge | 12 litres | 380 |
| Labour, gearbox change and tracking | 19 h | 1,520 |
| Labour, oil change and sampling | 6 h | 480 |
| Production downtime, gearbox failure | 26 h | 78,000 |
| Total | - | 95,390 |

The gearbox failure was the dominant cost and it was a genuine bearing life failure, not a maintenance error. The mistracking and the oil error added no unplanned downtime: both were found and corrected during running. The conveyor is on the monthly vibration route with points on the gearbox input and output bearing caps, and the oil temperature is checked on every shift round.
