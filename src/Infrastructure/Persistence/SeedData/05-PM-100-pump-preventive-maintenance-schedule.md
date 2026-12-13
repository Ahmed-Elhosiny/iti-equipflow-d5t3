---
title: PM-100 Centrifugal Pump Preventive Maintenance Schedule
type: MaintenanceGuide
equipment: P-101
line: Line-1
version: 2.3
source: EquipTech Plant Documentation Library - Maintenance Planning
format: PDF
synthetic: true
---
# PM-100 Centrifugal Pump Preventive Maintenance Schedule

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Schedule PM-100, revision 2.3. Preventive maintenance intervals for the CP-80-200 centrifugal pump family, covering P-101 on Line-1, P-201 on Line-2 and P-301 on Line-3. Intervals are in running hours; where a machine runs fewer hours, the calendar interval applies instead, whichever comes first. All work requires LOTO-001.

## 1. Schedule Overview

| Interval | Task package | Duration | Owner |
| Daily | Operator checks | 10 min | Line operator |
| Weekly | Vibration and leak route | 20 min | Operator |
| 500 hours | Bearing temperature and flush check | 1 h | Technician |
| 2000 hours | Grease, flush orifice clean, alignment check | 3 h | Technician |
| 8000 hours | Full overhaul, bearings and seal renewal | 8 h | Technician with engineer |

The schedule is loaded in the CMMS against each asset. A task is not closed until the reading and the parts used are recorded on the work order.

## 2. Daily Checks

With the pump running, check discharge pressure, motor current, bearing housing temperature by touch or infrared thermometer, and visible leakage at the seal. Listen for cavitation or bearing noise. Record the readings in the shift log. Any bearing housing temperature above 80 C or vibration that feels abnormal must be raised with the supervisor before the end of the shift.

## 3. Weekly Tasks

Measure vibration at the drive end and non-drive end bearing housings, horizontal and vertical, and record mm/s rms. Check the seal for drips and the coupling guard for looseness. Inspect for product or water leaks on the baseplate. Compare against the previous four weeks and flag any upward trend, even inside the alarm band.

## 4. 500 Hour Tasks

Check bearing housing temperature with a contact thermometer and compare it with the daily log. Confirm flow through the seal flush sight glass. Check the pump and motor mounting bolts for looseness with a torque wrench at the low end of the range. Clean dust from the bearing bracket and the motor cooling fins.

## 5. 2000 Hour Tasks

Re-grease both bearings with 25 g of NLGI grade 2 lithium-complex grease per bearing. Do not overfill. Remove and clean the 3.0 mm seal flush orifice and confirm flow. Check coupling alignment with a laser alignment tool; record offset and angular values. Inspect the elastomeric coupling element for cracks and glazing. Check the suction and discharge flange bolts to 120 Nm.

## 6. 8000 Hour Overhaul

Remove the pump from service, apply LOTO-001, and dismantle. Replace both SKF 6309 C3 bearings. Replace the mechanical seal, the casing gasket and the shaft sleeve. Measure wear ring clearance and replace the rings if the diametral clearance exceeds 0.80 mm. Check shaft runout; replace the shaft if runout exceeds 0.05 mm. Reassemble to the torque table, laser align, and run a 2 hour test before returning the pump to service.

## 7. Torque Reference Table

| Fastener | Size and grade | Torque |
| Casing and volute bolts | M16, 8.8 | 190 Nm |
| Bearing housing to bracket | M10, 8.8 | 45 Nm |
| Seal gland nuts | M10, A2-70 | 45 Nm |
| Baseplate anchor bolts | M20, 8.8 | 400 Nm |
| Coupling guard bolts | M8, 8.8 | 22 Nm |
| Suction and discharge flange bolts | M16, 8.8 | 120 Nm |

Tighten casing bolts in a star pattern in three passes: 60 Nm, 130 Nm, 190 Nm. Tighten flange bolts in a cross pattern. Use a calibrated torque wrench and record the wrench serial number on the work order.

## 8. Lubrication Reference

| Point | Lubricant | Quantity | Interval |
| Drive end bearing | NLGI 2 lithium-complex EP, Mobil XHP 222 | 25 g | 2000 h |
| Non-drive end bearing | NLGI 2 lithium-complex EP, Mobil XHP 222 | 25 g | 2000 h |
| Coupling element | None, dry | - | - |
| Baseplate bolts | Anti-seize, nickel grade | Thin film | On assembly |

Never mix grease types. If the grease in the housing is unknown, purge the housing completely before applying the specified grease.

## 9. Condition Monitoring Limits

| Measurement | Normal | Alarm | Trip |
| Vibration, mm/s rms | below 2.3 | 4.5 | 7.1 |
| Bearing housing temperature | below 75 C | 80 C | 90 C |
| Seal leakage | none | 3 drops per minute | steady stream |
| Discharge pressure | 6.0 to 6.8 bar gauge | below 6.0 bar | below 5.5 bar |
| Motor current | below 81 A | 85 A | 90 A |

The alarm values trigger an investigation within one shift. The trip values require an immediate stop. A trend that crosses an alarm band twice in four weeks is treated as a fault, not a nuisance alarm.
