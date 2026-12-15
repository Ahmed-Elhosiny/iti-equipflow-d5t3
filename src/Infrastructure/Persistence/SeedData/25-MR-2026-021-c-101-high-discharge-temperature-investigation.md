---
title: MR-2026-021 C-101 High Discharge Temperature Investigation
type: MaintenanceReport
equipment: C-101
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# MR-2026-021 C-101 High Discharge Temperature Investigation

*Synthetic sample document for a demo project, modelled on a real plant investigation. Not a real plant record and not for use on live equipment.*

Report MR-2026-021, revision 1.0, issued 2026-09-29. Investigation into four high discharge temperature trips on C-101 during August and September 2026, and the loss of plant instrument air that followed one of them. Prepared by the Line-1 reliability engineer, reviewed by the plant engineer.

## 1. Summary

C-101, the Line-1 rotary screw air compressor, tripped four times on high discharge temperature between 2026-08-11 and 2026-09-24. The alarm is 105 C and the trip is 110 C. Three of the four trips occurred between 13:00 and 16:00, in the hottest part of the day.

The investigation found two causes acting together. The oil cooler and the aftercooler were both partly blocked with dust and lint, which raised the discharge temperature by about 12 C at constant load. The thermostatic valve that controls oil flow to the cooler had a perished element and was passing too little oil through the cooler at low load, which added a further 8 to 10 C. The separator element differential pressure was also at 1.5 bar against a 1.4 bar replacement point, which raised the compression ratio and the discharge temperature again.

The trips were not a single fault. They were the result of three degraded items that individually would not have tripped the machine. One trip removed the plant instrument air for 4 minutes and stopped Line-2 on a valve fail position.

## 2. Asset History and Background

| Item | Detail |
| Equipment | C-101, oil flooded rotary screw compressor, 45 kW |
| Rated | 7.2 m3/min at 7.5 bar gauge, 82 A full load |
| Oil charge | 28 litres, OEM rotary screw lubricant |
| Cooling | Air cooled, ambient limit 45 C |
| Discharge temperature | Normal 75 to 95 C, alarm 105 C, trip 110 C |
| Oil change interval | 4000 h or 12 months |
| Separator element | 4000 h, replace at 1.4 bar differential |
| Intake filter | 2000 h |
| Running hours at report | 33 840 h |

The compressor serves the plant compressed air system, which supplies the instrument air header through AD-101 and AR-101. The machine was last serviced on 2026-03-18 at 31 200 hours: oil, oil filter, intake filter and separator element. At the time of that service the separator differential was 0.4 bar.

## 3. Chronology of Events

| Date | Time | Event |
| 2026-08-11 | 14:22 | Trip on high discharge temperature. Ambient 43 C. Reset after 25 minutes, machine ran normally |
| 2026-08-12 | 09:10 | Oil level checked, correct. Cooler fins blown out from outside, some dust removed. No further action |
| 2026-08-19 | 15:04 | Second trip on high discharge temperature. Ambient 44 C. Panel log shows 110 C reached in 9 minutes from start |
| 2026-08-20 | 08:30 | Maintenance attend. Thermostatic valve suspected, not proved. Separator differential measured 1.2 bar. Machine returned to service |
| 2026-09-02 | 13:51 | Third trip. Plant instrument air header fell to 4.6 bar. Line-2 stopped on a diverter valve fail position for 38 minutes |
| 2026-09-02 | 16:10 | Compressor restarted after cooling. Plant air restored |
| 2026-09-05 | 10:00 | Separator element replaced, differential 1.5 bar at removal. Discharge temperature 8 C lower at the same load |
| 2026-09-11 | 14:30 | Discharge temperature 106 C at 80 percent load, alarm only. Thermometric check of the cooler outlet shows a 9 C approach to ambient, against a design of 10 C at clean condition |
| 2026-09-18 | 09:00 | Oil cooler removed and chemically cleaned, 40 percent of the fin depth blocked with a felt-like dust and lint mat |
| 2026-09-24 | 13:15 | Fourth trip, 111 C. Thermocouple checked and found within 2 C of a certified reference |
| 2026-09-25 | 08:00 | Thermostatic valve element replaced. Element found perished and stuck in a partly closed position |
| 2026-09-26 | 10:00 | Machine run for 6 hours at 85 percent load in 41 C ambient. Discharge temperature stable at 92 C |
| 2026-09-29 | 09:00 | Report issued |

## 4. Findings and Evidence

| Finding | Evidence |
| Cooler fins blocked | 40 percent of the fin depth blocked at removal on 2026-09-18, with a mat of dust and packing line lint. The cooler had been blown out from outside only, which does not clear the fin depth |
| Thermostatic valve element perished | Element removed 2026-09-25, hardened and stuck, passing oil to the cooler bypass at low load |
| Separator element at end of life | 1.5 bar differential at removal on 2026-09-05 against a 1.4 bar replacement point, 5 500 hours after the previous element was fitted at the 2026-03-18 service |
| Discharge temperature sensor accurate | Thermocouple within 2 C of a certified reference at 100 C |
| Oil condition good | Sample 2026-09-18: viscosity within 6 percent of grade, water 180 ppm, iron 42 ppm, no oxidation rise |
| Ambient above design for part of the period | Ambient 43 to 44 C on three of the four trip days, against a 45 C cooler limit and a 40 C site design |

The separator element was replaced at 2026-09-05, which is 1 500 hours before its 4000 hour interval, because the differential reached the replacement point early. That early rise is itself a finding: the intake filter was changed at the same service and the intake is drawn from inside the compressor room, which is also where the packing line discharges dust.

## 5. Root Cause Analysis

Why did the compressor trip? The discharge temperature reached 110 C.

Why did the discharge temperature reach 110 C? The oil was not being cooled enough and the compression ratio was higher than design.

Why was the oil not cooled? The oil cooler had 40 percent of its fin depth blocked with a dust and lint mat, and the thermostatic valve was passing oil around the cooler instead of through it.

Why was the cooler blocked? The cooler is cleaned from the outside with air at every 2000 hour service, which does not reach the fin depth. There is no interval at which the cooler is cleaned properly, and no acceptance check on the cleaning.

Why was the thermostatic valve failed? The element is a wear item with no replacement interval in the maintenance schedule. It was not replaced at any service in 33 840 hours.

Why was the compression ratio high? The separator element reached 1.4 bar differential at 2 500 hours, half its nominal interval, because the intake air in the compressor room is dustier than the design assumption.

Root cause: the air cooler had no effective cleaning interval, and the thermostatic valve had no replacement interval, so two temperature control elements degraded together until the ambient temperature in August pushed the machine past its trip point. The separator element and the dusty intake air removed the remaining margin.

## 6. Corrective Actions Completed

| Action | Date | Status |
| Oil cooler removed and chemically cleaned, fin depth clear | 2026-09-18 | Complete |
| Separator element replaced | 2026-09-05 | Complete |
| Thermostatic valve element replaced | 2026-09-25 | Complete |
| Discharge temperature thermocouple checked against a reference | 2026-09-24 | Complete |
| Machine run at 85 percent load in 41 C ambient for 6 hours, stable at 92 C | 2026-09-26 | Complete |
| Oil sample taken and analysed | 2026-09-18 | Complete |

## 7. Preventive Actions and Open Items

| Action | Owner | Target |
| Add a chemical clean of the oil cooler and the aftercooler to the annual PM, with a photograph of the fin depth as the acceptance record | Maintenance planning | 2026-11-30 |
| Add the thermostatic valve element to the 8000 hour PM as a replacement item | Maintenance planning | 2026-11-30 |
| Change the separator element replacement to a differential based task at 1.2 bar, with the 4000 hour interval as the backstop | Maintenance planning | 2026-12-31 |
| Fit a dust filter panel on the compressor room intake louvre, and clean it monthly | Maintenance supervisor | 2027-01-31 |
| Add a daily maximum ambient and discharge temperature reading to the compressor log, with a 100 C early warning to the utilities operator | Production supervisor | 2026-11-15 |
| Review the instrument air ride-through: the receiver gave 4 minutes, the Line-2 stop needs 8 minutes for a controlled stop | Plant engineer | 2027-03-31 |

The last action is the one with the widest consequence. A compressor trip currently costs the plant a line stop, and the receiver volume is the only buffer. The options are a larger receiver, a second compressor on automatic start, or a controlled stop sequence for the lines that need less than the full instrument air pressure.

## 8. Cost, Downtime and Follow-Up

| Item | Quantity | Cost |
| Separator element | 1 | 1,240 |
| Thermostatic valve element | 1 | 480 |
| Oil cooler chemical clean | 1 | 950 |
| Labour | 26 h | 2,080 |
| Production downtime, Line-1 | 3.2 h | 9,600 |
| Production downtime, Line-2 | 0.63 h | 1,900 |
| Total | - | 16,250 |

C-101 is now on the monthly vibration route and the discharge temperature is logged daily with the ambient. The next oil sample is due at 1000 hours. This report is reopened if the discharge temperature exceeds 100 C at 80 percent load in an ambient below 40 C, because that would mean one of the three causes is still present.
