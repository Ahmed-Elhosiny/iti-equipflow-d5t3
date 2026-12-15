---
title: CM-100 Vibration and Lubricant Condition Monitoring Guide
type: MaintenanceGuide
equipment:
line:
version: 1.5
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# CM-100 Vibration and Lubricant Condition Monitoring Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide CM-100, revision 1.5. Plant wide condition monitoring standard for rotating equipment on all three production lines. It sets the measurement points, the severity limits, the sampling method and the escalation rules that the monthly vibration route and the quarterly oil sampling programme follow. Where a machine manual gives a tighter limit, the manual applies.

## 1. Purpose and Scope

Condition monitoring exists to find a fault while the machine is still running, so the repair can be planned into a shutdown instead of interrupting production. It does not replace the operator's daily checks or the preventive maintenance schedule. It applies to every motor above 15 kW, every pump, fan, gearbox and compressor on the plant, and to the oil filled gearboxes and hydraulic units listed in section 5.

The programme has two legs. Vibration is measured on a fixed route at a fixed interval, so the trend is comparable month to month. Lubricant analysis is taken from a fixed sample point at a fixed running condition, so the trend is comparable quarter to quarter. A single reading outside a limit is a question. A trend over three readings is a finding.

## 2. Measurement Points and Routes

Every machine has a fixed set of points, marked on the machine with a stainless disc at the bearing housing. The disc carries the point number, for example P101-DEH for P-101 drive end horizontal. Measure at the same point, in the same direction, with the same instrument, or the trend means nothing.

| Route | Machines | Points | Interval |
| R1, Line-1 | P-101, M-101, CV-101 head and tail, C-101 | 22 | Monthly |
| R2, Line-1 utilities | CT-101 fan and gearbox, E-101 (structural), FV-101 (structural) | 9 | Monthly |
| R3, Line-2 | P-201, M-201, CV-201, C-201 | 18 | Monthly |
| R4, Line-3 | P-301, M-301, CV-301, C-301 | 18 | Monthly |
| R5, Boiler house | BFP-101, B-101 burner fan, AD-101 fan | 8 | Monthly |

P-101 has four points: drive end horizontal and vertical, non-drive end horizontal and vertical, plus one axial point on the drive end. M-101 has the same five. The CT-101 fan has a point on each fan bearing and on the gearbox input and output bearing caps. Record the running speed, the load and the machine temperature with every measurement: a reading taken at 60 percent load cannot be compared with one taken at full load.

## 3. Vibration Severity Limits

Limits follow ISO 20816-3 for machines between 15 kW and 300 kW mounted on rigid foundations, group 2. Readings are overall velocity in mm/s rms from 10 Hz to 1 kHz.

| Zone | Limit | Meaning | Action |
| A | below 1.8 | New machine quality | None |
| B | 1.8 to 2.8 | Acceptable for long term operation | None, continue the route |
| C | 2.8 to 4.5 | Unsatisfactory for long term operation | Investigate within one shift, plan the repair |
| D | above 4.5 | Damage may occur | Stop the machine |

Machine specific limits override the general table. P-101, M-101 and the CT-101 fan all carry a stop limit of 7.1 mm/s rms and an alarm at 4.5 mm/s rms, because their bearing housings are rigidly mounted and their manuals set that band. The general table is used for machines with no specific manual entry.

| Machine | Alarm, mm/s rms | Stop, mm/s rms | Source |
| P-101 pump | 4.5 | 7.1 | Document CP-80-200-IOM |
| M-101 motor | 4.5 | 7.1 | Guide MG-M-101-1.1 |
| CT-101 fan | 4.5 | 7.1 | Guide MG-CT-101-1.2 |
| C-101 compressor | 4.5 | 7.1 | SOP-C-101-01 |
| CV-101 gearbox | 4.5 | 7.1 | Guide MG-CV-101-1.0 |
| BFP-101 pump | 4.5 | 7.1 | General table |

## 4. Vibration Signatures

The overall value tells you that something changed. The spectrum tells you what.

| Signature | Frequency | Likely cause |
| Unbalance | 1x running speed, radial, phase stable | Dirt on a fan, lost balance weight, worn impeller, eccentric pulley |
| Misalignment | 1x and 2x running speed, axial high | Coupling offset or angular error, soft foot |
| Looseness | 1x with harmonics and a raised noise floor | Loose baseplate bolt, worn bearing housing, cracked foot |
| Bearing defect | High frequency peaks with sidebands, then bearing frequencies | Spalling on the race, lubrication failure |
| Cavitation | Broadband high frequency, random | Low suction pressure, blocked strainer, high fluid temperature |
| Gear mesh | Gear mesh frequency with sidebands | Gear wear, tooth damage, oil starvation |
| Belt defect | 1x belt frequency, beats | Belt wear, mismatched set, wrong tension |
| Electrical | 2x line frequency, disappears when the power is removed | Rotor bar, stator winding, air gap |

A 2x line frequency peak at 100 Hz on a 50 Hz motor that disappears within one second of removing power is electrical, not mechanical. A 1x peak that stays after the power is removed is mechanical. That single test separates two very different repairs.

## 5. Lubricant Sampling

Oil samples are taken from a fixed point, with the machine at normal running temperature, after at least 20 minutes of running, using a clean sample bottle from a sealed pack. Take the sample from the sample valve after flushing 100 ml to waste, then fill the bottle to three quarters and cap it immediately.

| Machine | Lubricant | Point | Interval |
| P-101 bearings | NLGI 2 lithium-complex grease | Grease purge port, on re-grease | Annually |
| M-101 bearings | NLGI 2 polyurea grease | Grease purge port, on re-grease | Annually |
| CT-101 gearbox | ISO VG 220 mineral gear oil | Gearbox drain valve | Quarterly |
| CV-101 gearbox | ISO VG 220 mineral gear oil | Gearbox drain valve | Quarterly |
| C-101 compressor | OEM rotary screw lubricant | Oil sample valve | 1000 hours |
| Hydraulic power unit | ISO VG 46 antiwear | Sample valve | Quarterly |

Label every bottle with the machine tag, the point, the date, the running hours and the oil hours. An unlabelled sample is a wasted sample. Grease samples are taken from the purge port during re-greasing, not from the housing, because grease taken from the housing carries old degraded material and always looks bad.

## 6. Oil Analysis Limits

| Test | Normal | Alarm | Action at alarm |
| Viscosity at 40 C | within 10 percent of grade | 10 to 15 percent change | Check for the wrong top-up oil, water or oxidation |
| Water content | below 500 ppm | above 1000 ppm | Change the oil, find the water source |
| ISO 4406 cleanliness | 18/16/13 or better | 19/17/14 | Filter the oil, check the breather |
| Iron, ppm | below 100 | above 150 | Inspect for wear, shorten the interval |
| Copper, ppm | below 30 | above 50 | Check the cooler and the bushings |
| Silicon, ppm | below 20 | above 30 | Check the breather and the seals for dirt ingress |
| Particle quantifier index | below 50 | above 80 | Inspect for severe wear |
| Total acid number | within 0.5 mg KOH/g of new | rise above 1.0 | Change the oil, check for overheating |

A single high iron reading on a new oil charge is normal: the oil is picking up the assembly debris from the rebuild. A rising iron trend on an old oil charge is wear. Always read the trend, and always read the iron against the running hours since the oil change.

## 7. Alarm Escalation and Trend Rules

| Condition | Escalation |
| Reading in zone C, single reading | Investigate within one shift, record the finding, re-measure within one week |
| Reading in zone D | Stop the machine, apply LOTO-001, report to the plant engineer the same shift |
| Vibration doubles within one month | Treat as a fault even inside zone B, investigate within one week |
| Three consecutive readings rising by more than 20 percent | Open a predictive work order, plan the repair at the next stop |
| Oil water above 1000 ppm | Change the oil within one week, find and fix the source |
| Iron above 150 ppm with a rising trend | Plan an inspection at the next shutdown |

A trend that crosses an alarm band twice in four weeks is treated as a fault, not a nuisance alarm. The same rule applies to vibration and to oil results, and it exists because a machine that alarms, clears and alarms again is telling you the fault is load or temperature dependent, not that it has gone away.

## 8. Reporting and Records

Every route produces a report within 2 working days: the readings, the comparison against the previous four routes, the machines in alarm and the recommended action. The report goes to the line maintenance supervisor and the plant engineer. Readings are entered in the CMMS against the machine asset, not kept only in the instrument.

Keep the raw measurement files for 5 years. When a machine fails, the last 12 months of vibration and oil data are the evidence for the root cause, and without them the failure investigation becomes an opinion. Attach the trend to every maintenance report that concludes a bearing, gear or lubrication fault.

## 9. Instrument Care and Calibration

The vibration analyser is calibrated annually against a certified shaker and carries a sticker with the calibration due date. The accelerometer cable is checked for continuity at every route: a cable with an intermittent screen produces a reading that drops to half its true value and a machine that looks healthy when it is not.

| Item | Interval | Acceptance |
| Vibration analyser calibration | Annually | Certificate on file, sticker on the instrument |
| Accelerometer mounting | Before every route | Magnet clean, disc clean, firm contact |
| Cable and connector | Before every route | No intermittent reading when the cable is flexed |
| Tachometer | Annually | Within 1 rpm of a certified reference |
| Dew point meter | Annually | Within 1 C at the 3 C point |
| Sample bottles | Each sample | Sealed, in date, from the clean store |

Store the analyser in its case, not on a machine frame, and charge it at the end of every route. An analyser with a flat battery halfway through route R1 costs a month of trend data for every machine after the one where it died.
