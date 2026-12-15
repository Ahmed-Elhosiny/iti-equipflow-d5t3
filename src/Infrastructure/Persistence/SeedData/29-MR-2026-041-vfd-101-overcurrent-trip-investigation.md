---
title: MR-2026-041 VFD-101 Overcurrent Trip Investigation
type: MaintenanceReport
equipment: VFD-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-041 VFD-101 Overcurrent Trip Investigation

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-041, revision 1.0, issued 2026-10-15. Investigation into five overcurrent and over temperature trips on the CT-101 cooling tower fan drive VFD-101 between 2026-08-30 and 2026-10-09. Prepared by the plant electrician, reviewed by the plant engineer.

## 1. Summary

VFD-101, the 22 kW drive on the CT-101 cooling tower fan, tripped five times in six weeks: three times on overcurrent (F0001) and twice on drive over temperature (F0004). Each trip stopped the cooling tower fan. The first trip stopped the fan at 14:20 on a 41 C day and the Line-1 process outlet temperature reached 44.8 C within 25 minutes, one trip away from the 45 C process interlock.

The investigation found three causes, in order of importance. The drive heatsink was blocked with a felt-like mat of cooling tower drift and airborne lint, so the drive could not reject its own heat. The carrier frequency had been raised from the specified 4 kHz to 8 kHz during a contractor visit on 2026-07-14, which increases the drive losses by about 40 percent and derates the drive above 40 C ambient. The fan motor's non-drive end bearing was dry and dragging, which raised the running current by 3.5 A and made the overcurrent trip easier to reach.

The drive was not faulty. It was doing what it was set up to do: trip before it destroyed itself.

## 2. Asset History and Background

| Item | Detail |
| Equipment | VFD-101, 22 kW heavy duty, 42 A output, 400 V |
| Motor | CT-101 fan motor, 18.5 kW, 35 A, 1475 rpm |
| Supply | MCC 3B, way 3B-21, 63 A MCCB set 50 A |
| Control | Sensorless vector, 30 to 50 Hz, 30 s ramps |
| Carrier frequency, specified | 4 kHz |
| Ambient limit | 40 C without derating |
| Enclosure | IP21, inside the MCC 3B enclosure |
| Fan duty | 329 rpm at 50 Hz through a 4.5 to 1 gearbox |
| Trip events before this series | none in 3 years |

The drive and the fan motor were installed in 2023. The drive had run for three summers without a trip. The MCC 3B enclosure is in the Line-1 substation, which is ventilated but not air conditioned, and the enclosure internal temperature tracks the outdoor temperature with a lag of about 2 hours and a rise of 6 to 8 C.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-07-14 | 10:00 | Contractor attends to a nuisance trip on a different drive on MCC 3B. Carrier frequency on VFD-101 raised to 8 kHz, recorded on the contractor report as a noise reduction measure |
| 2026-08-30 | 14:20 | VFD-101 trips F0001 overcurrent at 48 Hz. Ambient 41 C. Fan stopped, process outlet 44.8 C at 14:45 |
| 2026-08-30 | 14:50 | Drive reset, fan restarted, ran to the end of the shift. No investigation raised |
| 2026-09-06 | 13:05 | Second trip, F0004 drive over temperature. Drive heatsink measured 84 C with a contact thermometer |
| 2026-09-06 | 15:30 | Heatsink blown out with compressed air from outside the enclosure. Some lint removed. Drive returned to service |
| 2026-09-17 | 14:40 | Third trip, F0001. Motor current at the time of trip 41 A against a normal 35 A |
| 2026-09-18 | 09:00 | Motor current measured with the drive in manual at 50 Hz: 38.5 A, all phases balanced within 1 A. Motor insulation 320 MOhm |
| 2026-09-24 | 13:30 | Fourth trip, F0004. Heatsink 88 C |
| 2026-09-26 | 08:00 | Drive parameter set read and compared with the printed copy in the enclosure door. Carrier frequency found at 8 kHz against 4 kHz on the printed set |
| 2026-09-26 | 10:00 | Carrier frequency reset to 4 kHz. Heatsink removed and cleaned, the blockage was inside the fin stack, not on the outer face |
| 2026-10-02 | 11:00 | Fan motor non-drive end bearing found dry and rough when turned by hand with the fan locked out. Bearing replaced, 6309 C3, greased 25 g |
| 2026-10-03 | 09:00 | Fan run at 50 Hz, current 34.8 A, heatsink 61 C at 38 C ambient |
| 2026-10-09 | 14:30 | Fifth trip, F0001, 3 seconds after a start at 42 Hz. Drive DC bus ripple measured high, output current imbalance 6 percent on one phase |
| 2026-10-10 | 08:00 | Spare drive fitted from store, parameter set loaded from the printed copy, 4 kHz |
| 2026-10-10 | 15:00 | Fan run for 6 hours at 50 Hz in 39 C ambient. Heatsink 63 C, current 34.9 A, no trip |
| 2026-10-15 | 09:00 | Report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Heatsink blocked inside the fin stack | Fin stack removed 2026-09-26, 60 percent of the fin depth blocked with a mat of drift and lint. External blowing does not reach it |
| Carrier frequency changed to 8 kHz | Parameter read against the printed parameter set, 2026-09-26. Contractor report 2026-07-14 records the change |
| Fan motor bearing dry and rough | Non-drive end bearing turned by hand 2026-10-02, rough and dry. Bearing replaced |
| Motor current 3.5 A above normal | 38.5 A measured 2026-09-18 against 35 A nameplate and 34.8 A after the bearing replacement |
| Drive output stage failed | DC bus ripple high and output current imbalance of 6 percent on one phase on 2026-10-09. The drive was replaced, not repaired |
| Enclosure internal temperature above ambient | 47 C inside the MCC 3B enclosure at 13:00 on 2026-09-24, ambient 39 C |
| No derating applied for ambient | The drive was set for full 22 kW output at 47 C enclosure temperature, which is outside its 40 C rating without derating |

The fifth trip was a genuine drive failure, not a repeat of the first four. The output stage had been running for six weeks at 8 kHz with a blocked heatsink, and the thermal cycling on the IGBT modules is the most likely cause of the failure. The drive was 3 years old with 26 400 running hours.

## 5. Root Cause Analysis

Why did the drive trip on overcurrent? The drive reached its current limit and the load was too high for the speed.

Why was the load too high? The fan motor bearing was dragging, adding about 3.5 A, and the drive was operating in a derated thermal condition, so its current limit was effectively lower than the motor's need.

Why was the drive thermally derated? The heatsink was blocked with drift and lint, and the carrier frequency was double the specified value, which increased the switching losses by about 40 percent.

Why was the carrier frequency changed? A contractor raised it on a different drive's work order as a noise reduction measure, and applied the same change to VFD-101 without a management of change.

Why was the heatsink blocked? The drive sits in an MCC enclosure in a dusty, humid location 30 m from a cooling tower, and no PM task includes cleaning inside the fin stack. The external blow-out at 2000 hours does not clear it.

Why was the fan motor bearing dry? The fan motor is not in any greasing route. The motor has grease nipples and a 4000 hour regreasing interval, and it was never greased in 3 years.

Root cause: three independent maintenance gaps. The drive heatsink had no internal cleaning task, the fan motor had no lubrication task, and there was no control over parameter changes on the plant drives. Any one of them alone would have been tolerated. Together they removed the drive's entire margin on the hottest days of the year.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Carrier frequency restored to 4 kHz on VFD-101 | 2026-09-26 | Complete |
| Heatsink removed, fin stack cleaned, refitted with new thermal pad | 2026-09-26 | Complete |
| Fan motor non-drive end bearing replaced and greased, 25 g | 2026-10-02 | Complete |
| Failed drive replaced with the store spare, parameter set loaded from the printed copy | 2026-10-10 | Complete |
| Failed drive returned to the OEM for a failure analysis under warranty | 2026-10-12 | Complete |
| Six hour loaded run recorded after the repair | 2026-10-10 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Add an annual task to remove and clean the VFD-101 heatsink fin stack, with a photograph as the record | Maintenance planning | 2026-11-30 |
| Add the CT-101 fan motor to the greasing route at 4000 hours, 25 g per bearing, NLGI 2 polyurea | Maintenance planning | 2026-11-30 |
| Introduce a parameter change control: any drive parameter change is recorded on a work order, with the before and after value and the reason | Plant engineer | 2026-12-31 |
| Fit an enclosure fan and filter to MCC 3B, or derate the drives for the measured 47 C internal temperature | Plant engineer | 2027-03-31 |
| Add a monthly heatsink temperature reading on VFD-101 and VFD-201 to the electrical route, alarm at 75 C | Maintenance planning | 2026-12-31 |
| Review every drive on the plant for a carrier frequency that does not match its printed parameter set | Plant electrician | 2027-01-31 |
| Hold a second spare drive at the plant, or agree a 24 hour loan arrangement with the OEM | Maintenance planning | 2027-02-28 |

The enclosure temperature action is the one that removes the underlying condition. A drive rated for 40 C that lives in a 47 C enclosure will keep tripping on the hottest days whatever the cleaning interval, and the fan is the only cooling for the Line-1 circuit.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Replacement drive, 22 kW | 1 | 6,900 |
| Fan motor bearing | 1 | 210 |
| Heatsink thermal pad and cleaning | 1 | 180 |
| Labour, electrical and mechanical | 28 h | 2,240 |
| Production downtime, five fan stops | 5.1 h | 15,300 |
| Total | - | 24,830 |

The fan stops were short because the fan can be reset and restarted, but each one put the process within 0.2 C of the 45 C interlock. The drive is now monitored on the monthly electrical route and the heatsink temperature is read at every visit. The OEM failure analysis on the returned drive is expected within 30 days and will be added to this report as an appendix when it arrives.
