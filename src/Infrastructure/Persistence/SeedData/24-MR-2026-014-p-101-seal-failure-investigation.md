---
title: MR-2026-014 P-101 Repeated Mechanical Seal Failure Investigation
type: MaintenanceReport
equipment: P-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-014 P-101 Repeated Mechanical Seal Failure Investigation

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-014, revision 1.0, issued 2026-11-24. Investigation into three mechanical seal failures on P-101 within 11 months. Prepared by the Line-1 reliability engineer, reviewed by the plant engineer. Distribution: maintenance manager, EHS manager, maintenance planning.

## 1. Summary

P-101, the Line-1 cooling water pump, failed its mechanical seal three times in 11 months: 2026-01-14, 2026-08-03 and 2026-11-06. Each failure was a leak at the seal gland, each was repaired with a new John Crane Type 21 seal, and each repair was correct in itself. The repeat failures were not a seal quality problem and not an assembly problem.

The investigation found a single cause with one contributing factor. The API Plan 11 seal flush line was blocked by calcium carbonate deposit in the 3.0 mm flush orifice, so the seal chamber ran with little or no flush flow and the seal faces ran hot and dry. The circuit carries suspended solids averaging 620 mg/l, well above the 500 mg/l limit in the pump manual, and there is no strainer on the flush take-off. The contributing factor is the PM-100 interval: the flush orifice is checked at 2000 running hours, which at the present solids loading is roughly twice as long as the orifice survives.

Two corrective actions are complete and the pump has run 480 hours since the last repair with no leak. Two actions remain open, including the change to PM-100.

## 2. Asset History and Background

| Item | Detail |
| Equipment | P-101, OEM model CP-80-200, close-coupled 45 kW motor |
| Service | Line-1 cooling water, sump to E-101, 120 m3/h at 6.4 bar |
| Seal | John Crane Type 21, 45 mm, carbon against silicon carbide, FKM |
| Flush | API Plan 11 from discharge, 3.0 mm orifice, OR-3.0-SS |
| Bearings | SKF 6309 C3, both positions, 25 g grease at 2000 h |
| Running hours at report | 41 260 h since installation |
| Seal failures in life | 6, of which 3 in the last 11 months |
| Last overhaul | 2026-02-19, 8000 hour overhaul, bearings and wear rings |

The pump had three seal failures in its first nine years. The recent rate is six times the earlier rate, which is what made this an investigation rather than a repair. The wear ring clearance measured at the last overhaul was 0.42 mm, inside the 0.30 to 0.50 mm band, so internal recirculation from wear ring leakage is not the cause.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-01-09 | 06:40 | Operator notes a light drip at the P-101 seal gland on the shift round. Seal flush sight glass shows no flow |
| 2026-01-09 | 09:15 | Flush orifice removed and cleaned, heavy white deposit found, flow restored. Pump returned to service |
| 2026-01-14 | 21:30 | Seal fails, steady stream at the gland. Pump stopped, line stopped |
| 2026-01-15 | 08:00 | New seal fitted, setting dimension 32.0 mm, 10 minute run-in clean. Seal kit 1,850 |
| 2026-02-19 | 10:00 | Planned 8000 hour overhaul. Bearings, gasket, shaft sleeve and wear rings replaced. Wear ring clearance 0.42 mm |
| 2026-07-28 | 07:20 | Weekly operator vibration check shows P-101 at 3.1 mm/s rms, up from 2.2 mm/s rms in June. Trended, no action, below the 4.5 mm/s alarm |
| 2026-08-01 | 14:05 | E-101 water side pressure drop recorded at 0.71 bar against a 0.38 bar clean value. Fouling alarm raised |
| 2026-08-03 | 03:10 | Seal fails on night shift, spray at the gland. Pump stopped, LOTO-001 applied at 3B-12 |
| 2026-08-04 | 11:00 | New seal fitted. Flush orifice found blocked with deposit for the second time. Sight glass flow restored |
| 2026-08-05 | 09:30 | Water sample taken from the Line-1 sump: suspended solids 610 mg/l, conductivity 940 microsiemens per cm |
| 2026-09-16 | 08:00 | CT-101 basin cleaned after a deferred Q2 clean. Silt depth 180 mm at the sump end |
| 2026-10-22 | 10:00 | Water sample repeated: suspended solids 640 mg/l, no improvement after the basin clean |
| 2026-11-06 | 05:45 | Third seal failure. Pump stopped. Line down 4 hours 20 minutes |
| 2026-11-12 | 13:00 | Sump S-101 vacuum cleaned, 0.9 m3 of silt removed |
| 2026-11-18 | 15:30 | Flow switch FS-103 fitted in the seal flush line, alarm at the control system on low flow |
| 2026-11-20 | 11:00 | 200 micron strainer fitted in the flush take-off from the discharge line |
| 2026-11-24 | 09:00 | Investigation report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Flush orifice blocked at each failure | Orifice removed and inspected after the 2026-01-09, 2026-08-04 and 2026-11-06 events. White crystalline deposit, identified as calcium carbonate, reducing the 3.0 mm bore to under 0.5 mm |
| No flush flow before each failure | Flush sight glass observed dry or discoloured on the shift round before the 2026-01-09 and 2026-11-06 failures |
| Seal faces destroyed by heat | Faces from the 2026-08-03 seal show a blue tint and carbon transfer to the silicon carbide face, the signature of dry running |
| Circuit solids above the design limit | Sump samples 610 to 640 mg/l suspended solids against the 500 mg/l limit in the pump manual |
| E-101 fouled by the same solids | Water side pressure drop 0.71 bar on 2026-08-01 against 0.38 bar clean, restored to 0.41 bar after cleaning on 2026-08-14 |
| Pump vibration rise followed the flush blockage | Vibration rose from 2.2 to 3.1 mm/s rms in the six weeks before the August failure, consistent with a seal face running hot |
| Seal setting dimension correct at each rebuild | 32.0 mm recorded on all three work orders, verified by the plant engineer after the third failure |

The seal failures were not caused by the seal, the setting dimension, the alignment or the operator. All three rebuilds met the procedure, and the third failure occurred 480 hours after a rebuild that was independently checked.

## 5. Root Cause Analysis

Why did the seal fail? The faces ran dry and overheated.

Why did the faces run dry? The API Plan 11 flush flow stopped.

Why did the flush flow stop? The 3.0 mm orifice blocked with calcium carbonate deposit.

Why did the orifice block? The cooling water carries 620 mg/l of suspended solids and a high hardness, and the deposit forms in the orifice bore where the velocity drops and the water warms.

Why do the solids stay in the circuit? The Line-1 cooling water circuit has no side stream filtration, the CT-101 basin silt was allowed to build up when the Q2 clean was deferred, and the sump has no barrier before the pump suction.

Root cause: the seal flush take-off has no filtration and the circuit operates outside the water quality basis of the pump manual, so the flush orifice blocks and the seal runs dry. The absence of any flush flow indication meant the condition was invisible until the seal leaked.

Contributing factor: the PM-100 flush orifice check is at 2000 running hours. At 120 m3/h and the present solids loading, the orifice blocks in about 900 to 1100 running hours, so the PM interval is longer than the failure interval. That is why the January blockage was found by an operator and not by the PM.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Flush flow switch FS-103 installed, low flow alarm to the control system | 2026-11-18 | Complete |
| 200 micron strainer fitted in the flush take-off, with a differential gauge | 2026-11-20 | Complete |
| Sump S-101 vacuum cleaned | 2026-11-12 | Complete |
| Seal replaced with a new Type 21, 32.0 mm setting dimension, 2 hour run-in recorded | 2026-11-07 | Complete |
| Operators briefed on the FS-103 alarm response: stop the pump, do not reset and continue | 2026-11-21 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Change PM-100 flush orifice check from 2000 h to 1000 h, and add the flush flow test to the 500 h task | Maintenance planning | 2026-12-31 |
| Raise MOC-2026-009 for the PM-100 change and issue PM-100 revision 2.4 | Plant engineer | 2026-12-31 |
| Engineering study for side stream filtration on the Line-1 cooling water circuit, 5 percent of flow through a 50 micron filter | Plant engineer | 2027-02-28 |
| Water treatment programme review with the contractor, target suspended solids below 200 mg/l and hardness below 300 mg/l | EHS manager | 2027-01-31 |
| Add the CT-101 basin clean to the quarterly PM with a hold point, no deferral without the plant engineer | Maintenance planning | 2026-12-31 |
| Add the flush flow check to the operator shift round for P-101 | Production supervisor | 2026-12-15 |

The PM-100 change is the action that prevents the next failure. The strainer and the flow switch protect the pump once the orifice starts to block, but they do not stop the deposit forming. Until PM-100 is revised, the technician is instructed to clean the orifice at every 500 hour visit.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Mechanical seal kits | 3 | 5,550 |
| Seal setting fixture wear parts | 1 set | 320 |
| Labour, three seal replacements | 22 h | 1,760 |
| Labour, flush switch and strainer installation | 9 h | 720 |
| Sump and basin cleaning | 2 events | 2,400 |
| Production downtime | 11.5 h | 34,500 |
| Total | - | 45,250 |

The direct maintenance cost is small compared with the production loss. The pump is monitored on the monthly vibration route and the seal flush flow is logged every shift. The next review of this report is at 2000 running hours after the 2026-11-07 repair, or at the next seal event, whichever comes first.
