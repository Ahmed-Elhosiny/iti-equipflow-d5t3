---
title: COM-100 Commissioning and Handover Procedure
type: SOP
equipment:
line:
version: 1.1
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# COM-100 Commissioning and Handover Procedure

*Synthetic sample document for a demo project, modelled on real procedures. Not an approved plant procedure and not for use on live equipment.*

Procedure SOP-COM-100, revision 1.1. Covers the commissioning of new or modified equipment on the plant and its handover to operations and maintenance. Applies to every project that adds or changes a machine, a system or an instrument loop, including the replacement of a like for like unit where the isolation points change. Owner: Plant Engineer.

## 1. Purpose and Scope

Commissioning is the process that proves the equipment does what the design says, that it is safe to operate, and that the people who will run and maintain it know how. Handover is the moment the responsibility passes from the project to operations and maintenance, and it only happens when the evidence exists.

This procedure does not cover the design, procurement or construction phases, other than the interfaces described here. It does not replace the vendor's own commissioning instructions, which are followed alongside this procedure.

## 2. Roles and Responsibilities

| Role | Responsibility |
| Project engineer | Owns the commissioning plan, the punch list and the handover pack |
| Commissioning technician | Performs the tests, records the results, signs the test sheets |
| Operations supervisor | Accepts the equipment, confirms the operators are trained, signs the handover |
| Maintenance supervisor | Confirms the asset register, the PM tasks and the spares are in place, signs the handover |
| Plant engineer | Approves the commissioning plan, approves any deviation, authorises the reliability run |
| EHS manager | Confirms the risk assessment, the isolation points and the permits are in place |
| Electrical engineer | Confirms the protection settings, the earth loop and the arc flash label |

No one signs for a discipline they do not own. A handover signed by the project engineer on behalf of operations is not a handover, and the equipment remains the project's responsibility.

## 3. Mechanical Completion

Mechanical completion is declared when the equipment is installed, aligned, lubricated and mechanically complete, with no rotating element yet run under power. The checks are recorded on a completion sheet with the measured value against the acceptance.

| Check | Acceptance |
| Baseplate and foundation | Grouted, level within 0.5 mm per metre, anchor bolts torqued to the drawing |
| Coupling alignment, cold | 0.05 mm parallel offset, 0.03 mm per 100 mm angular |
| Coupling gap | 3.0 mm plus or minus 0.5 mm for the P-101 family |
| Guards and handrails | Fitted, all fasteners present, 1.1 m handrail at any platform |
| Lubrication | Correct grade, correct quantity, recorded |
| Rotation | Free by hand, no rubbing, no tight spot |
| Instrument installation | Correct orientation, correct range, impulse lines fitted and supported |
| Cable termination | Correct gland, correct torque, earth conductor connected |
| Labels and tagging | Equipment tag, valve numbers, cable numbers, all matching the drawings |

A mechanical completion certificate with open items is a conditional completion. The condition is recorded, the item is categorised as a punch list item, and the category decides whether the equipment can run.

## 4. Loop Checks and Instrument Calibration

Every instrument loop is checked from the field device to the control system display and back, with the actual signal, not with a simulated value at the controller.

| Step | Check |
| 1 | Calibrate the transmitter across its range at 0, 25, 50, 75 and 100 percent, record the as-found and as-left values |
| 2 | Inject the signal at the field terminals, confirm the reading at the control system matches within 0.5 percent of span |
| 3 | Confirm the controller output drives the final element through the full stroke |
| 4 | Confirm the final element position feedback matches the actual position within 1 percent |
| 5 | Confirm the fail action: remove the air and confirm the valve goes to its designed fail position |
| 6 | Confirm the alarms and trips at the set point, not at a point near it |
| 7 | Record the instrument tag, range, serial number, calibration date and the technician |

The loop check sheet is signed for each loop. A loop that has not been checked is left in manual with a warning tag, and the equipment is not handed over until the loop is checked and signed.

## 5. Motor Solo Run and Rotation Checks

The motor is run uncoupled first, so that a motor fault does not damage the driven machine and a driven machine fault does not look like a motor fault.

| Check | Acceptance |
| Direction of rotation | Correct for the driven machine, confirmed before coupling |
| No load current | Within the nameplate band, balanced within 5 percent between phases |
| Vibration, uncoupled | below 2.8 mm/s rms |
| Bearing temperature after 1 hour | below 70 C, stable |
| Winding temperature | below 130 C |
| Solo run duration | 4 hours for a motor above 30 kW, 1 hour below |
| Insulation resistance before the run | above 100 MOhm at 500 V |

After the solo run, the coupling is fitted, the alignment is re-checked hot where the service temperature is above 80 C, and the machine is run coupled for the first time with the process isolated and the discharge open to a safe location.

## 6. Pressure Testing and Flushing

| System | Test | Acceptance |
| New pipework, liquid | Hydrostatic at 1.5 times design | 30 minutes, no leak, no pressure drop |
| New pipework, steam | Hydrostatic at 1.5 times design, then a steam warm up | No leak at working pressure |
| Modified existing system | Hydrostatic at 1.0 times design | 15 minutes, no leak |
| Oil system | Flush to ISO 4406 17/15/12 | Particle count from a sample at the return filter |
| Cooling water system | Flush to clear water at the strainer | No visible solids at the 3 mm strainer |
| Instrument air | Blow through, dew point check | 3 C pressure dew point at the header |

Flush the oil system with the bearings bypassed, or with the oil flushing through a temporary filter skid, never through a new gearbox or a new bearing housing. Flush until the particle count meets the target, then change the filter and fill with the final oil charge. A gearbox that is commissioned with construction debris in the oil will fail within the first 500 hours.

## 7. Punch List Categories

| Category | Definition | Effect on the schedule |
| A | Prevents safe start, or would damage the equipment | Must be cleared before the first run |
| B | Prevents handover, but not a safe run | Must be cleared before the handover signature |
| C | Cosmetic, documentation or minor defect | Must be cleared within 30 days of handover |
| D | Design change or improvement | Raised as a separate work order, not part of the project |

Every punch list item has an owner and a target date. An item with no owner is not a punch list item, it is a wish. The list is reviewed at every commissioning meeting and closed items are signed off by the person who raised them, not by the project engineer.

## 8. Performance and Reliability Run

The reliability run proves that the equipment runs at duty for a sustained period without intervention. For a new machine on the plant, the run is 72 hours continuous at the design duty.

| Criterion | Requirement |
| Duration | 72 hours continuous at design duty |
| Availability | above 98 percent, no unplanned stop longer than 15 minutes |
| Trips | no trip on a process protection |
| Vibration | within zone B, no upward trend over the run |
| Bearing temperature | stable, below the alarm value |
| Output | design flow, head or pressure within 5 percent |
| Instrument loops | all in automatic for the last 24 hours of the run |
| Operator intervention | only routine checks, no manual override |

A trip during the reliability run restarts the clock. A trip caused by an instrument that was left in manual is still a trip, and it is recorded as a commissioning defect, because the same thing will happen to an operator at 3 am.

## 9. Handover Documentation and Training

The handover pack is the evidence that the equipment can be operated and maintained by the plant without the project team.

| Document | Content |
| As built drawings | P and ID, single line diagram, layout, marked up to the installed condition |
| Vendor manuals | Operating and maintenance manuals, in the plant document system, indexed |
| Test records | Mechanical completion, loop checks, solo run, pressure test, reliability run |
| Calibration certificates | Every instrument, with the range and the next due date |
| Asset register | Equipment tag, parent system, criticality, warranty dates, all entered in the CMMS |
| PM tasks | The preventive maintenance tasks loaded against the asset, with the intervals |
| Spare parts | The recommended spare list, checked against the stock and the criticality |
| Isolation points | Every energy source and its isolation point, added to LOTO-001 and to the equipment label |
| Risk assessment | Updated for the new equipment, signed by the EHS manager |
| Training record | Operators and technicians trained, with the content and the date |

The isolation points are added to LOTO-001 before handover, not after. An equipment item that is in service but not in the lockout procedure is a live hazard, and the EHS manager is informed the same day if the addition has not been made.

Training is delivered before handover and covers normal operation, the alarms and trips, the shutdown sequence, the isolation points and the first line maintenance. The operators who will run the equipment sign the training record. A handover without trained operators is a handover of a machine nobody can safely run, and operations may refuse it.
