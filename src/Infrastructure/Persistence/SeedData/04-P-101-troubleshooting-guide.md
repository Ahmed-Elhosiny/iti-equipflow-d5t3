---
title: P-101 Centrifugal Pump Troubleshooting Guide
type: TroubleshootingGuide
equipment: P-101
line: Line-1
version: 2.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# P-101 Centrifugal Pump Troubleshooting Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide TG-CP-2.0, revision 2.0. Symptom to cause to fix reference for the CP-80-200 centrifugal pump. Applies to P-101, P-201 and P-301. Always apply LOTO-001 before opening any part of the pump.

## 1. How to Use This Guide

Find the symptom in the section heading, read the causes in order of likelihood, and apply the check before the fix. Each row gives the cause, the check that confirms it, and the corrective action. Never replace a component before the check confirms the cause. Record the finding against the work order so the fault history stays accurate.

## 2. Bearing Housing Overheating

P-101 overheating is most often a bearing housing problem, not a process problem. The four common causes, in order of frequency, are over-greasing, loss of seal flush causing hot flush water to reach the bearing bracket, misalignment between pump and motor, and a failing bearing.

| Cause | Check | Fix |
| Over-greased bearing | Grease escaping past the seals, housing above 80 C within 30 minutes of greasing | Remove the grease nipple, purge excess grease, refill to 40 % of free volume, 25 g per bearing |
| Failing bearing | Growling or rumbling noise, vibration above 4.5 mm/s rms, brass particles in the grease | Replace the bearing, SKF 6309 C3, both positions |
| Misalignment | Coupling runs hot, vibration highest at 1x running speed | Laser align to 0.05 mm offset and 0.03 mm per 100 mm angular |
| Blocked seal flush | Seal chamber hot to touch, flush sight glass dry or discoloured | Clear the 3.0 mm flush orifice, restore API Plan 11 flow |
| Cooling air restricted | Dust on the bearing bracket fins, ambient above 45 C | Clean the fins, remove obstructions around the pump |
| Pump run out at shut-off | Discharge valve closed or throttled below 36 m3/h | Open the discharge valve to the duty point |

Bearing housing temperature alarm is 80 C and trip is 90 C. A housing that reaches 80 C within 30 minutes of a grease service is almost always over-greased. Stop the pump at 90 C. Running a bearing above 90 C degrades the grease base oil and the bearing will fail within weeks.

## 3. High Vibration

| Cause | Check | Fix |
| Cavitation | Crackling noise like gravel, vibration rises with flow, discharge pressure fluctuates | Raise suction pressure, clean the suction strainer, open the suction valve fully |
| Worn wear rings | Vibration steady, discharge pressure low, flow high | Replace casing and impeller wear rings, restore clearance to 0.30 to 0.50 mm |
| Loose baseplate | Vibration highest at the baseplate bolts | Re-torque the M20 anchor bolts to 400 Nm |
| Bent shaft | Runout above 0.05 mm measured at the shaft end | Replace the shaft and shaft sleeve |
| Coupling wear | Visible play in the elastomeric element | Replace the coupling element CE-100-SP |

Vibration is measured in mm/s rms at the bearing housing, horizontal and vertical. Above 4.5 mm/s rms the pump is in alarm and must be investigated within one shift. Above 7.1 mm/s rms stop the pump. A vibration reading that doubles within one week means a mechanical fault is progressing.

## 4. Low Discharge Pressure

| Cause | Check | Fix |
| Suction strainer blocked | Pressure drop across the strainer above 0.3 bar | Clean or replace the strainer basket |
| Suction valve partly closed | Valve position indicator | Open the suction valve fully |
| Air in the casing | Pressure fluctuates, pump noisy | Vent the casing at the top plug, check the suction line for a high point |
| Worn impeller | Flow high, head low, wear ring clearance above 0.80 mm | Replace the impeller and wear rings |
| Wrong rotation | Pump runs, pressure near zero | Swap two motor phases at the terminal box |
| Discharge valve throttled | Valve position indicator | Open to the duty point |

A pump that runs with normal current but almost no head is normally rotating backwards or is air bound. Check rotation before dismantling anything.

## 5. High Motor Current

| Cause | Check | Fix |
| Pump running beyond rated flow | Flow above 120 m3/h | Throttle the discharge valve to the duty point |
| Mechanical binding | Shaft will not turn freely by hand when isolated | Strip the pump, check the wear rings for rubbing |
| Misalignment | Coupling hot, vibration at 1x | Laser align the coupling |
| Bearing failure | Noise and heat at the bearing housing | Replace the bearing |
| Motor fault | Current high on all phases with the pump decoupled | Test the motor, check winding resistance and insulation |

Motor current above nameplate full load current for more than 10 minutes will trip the overload. Do not increase the overload setting to keep the pump running: find the cause.

## 6. Seal Leakage

| Cause | Check | Fix |
| Dry running | Seal leaks immediately after a run-dry event | Replace the mechanical seal |
| Blocked flush orifice | No flow at the flush sight glass | Clear the 3.0 mm orifice |
| Worn seal faces | Steady drip, increasing over weeks | Replace the seal, John Crane Type 21, 45 mm |
| Damaged elastomer | Leak at the seal collar, fluid incompatible with FKM | Replace with the correct elastomer grade |
| Shaft sleeve worn or grooved | Groove visible under the seal | Replace the shaft sleeve SS-CP80-45 |

A new single mechanical seal should show no visible drip after a 10 minute run-in. A seal that drips more than 3 drops per minute must be replaced. Never tighten the gland to stop a leak on a mechanical seal: the gland is not a packing gland and tightening it distorts the seal faces.

## 7. Noisy Operation and Cavitation

Cavitation sounds like gravel or marbles passing through the pump. It happens when the absolute pressure at the impeller eye falls below the vapour pressure of the liquid. P-101 needs 3.2 m of NPSH at rated flow. Common causes are a blocked suction strainer, a suction line partly closed, a suction lift that is too high, or fluid temperature above the design value. Cavitation destroys the impeller and the seal within days. If cavitation is heard, reduce flow first, then find the suction restriction.

## 8. Pump Will Not Prime

Check, in order: the casing vent is open and liquid runs free from it, the suction valve is fully open, the suction line has no high point that traps air, the foot valve holds, and the suction lift is within the pump's capability. A centrifugal pump cannot self-prime without liquid in the casing. Never run P-101 dry to try to prime it: 5 seconds of dry running is enough to destroy the seal faces.

## 9. When to Escalate

Escalate to the plant engineer, rather than repairing on shift, when: the same fault recurs within 30 days, the fault is a repeated seal failure on the same pump, the repair needs the pump removed from the baseplate, or the fault involves the motor windings. Record the symptom, the confirmed cause, the parts used and the running hours in the CMMS work order so the fault history stays searchable.
