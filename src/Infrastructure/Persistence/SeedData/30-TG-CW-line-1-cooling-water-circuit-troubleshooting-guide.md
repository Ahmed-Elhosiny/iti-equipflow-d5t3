---
title: Line-1 Cooling Water Circuit Troubleshooting Guide
type: TroubleshootingGuide
equipment:
line: Line-1
version: 1.0
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# Line-1 Cooling Water Circuit Troubleshooting Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide TG-CW-1.0, revision 1.0. Symptom based troubleshooting for the Line-1 cooling water circuit as a whole: the CT-101 cooling tower, the sump S-101, the pump P-101, the flow control loop FIC-101 with FV-101 and FT-101, and the plate heat exchanger E-101. Use it when a symptom could belong to more than one item of equipment, and use the individual equipment documents once the fault is located.

## 1. How to Use This Guide

Find the symptom in the section heading. Each section lists the causes in order of likelihood, the check that confirms the cause, and the action. Work through the checks in order: the circuit is a chain, and the cheapest check is usually at the start of the chain.

The circuit has one rule that explains most faults: flow, temperature and pressure drop tell you which of the four items is at fault. Flow low with normal pressure drop means a supply problem at the pump or the tower. Flow normal with a high pressure drop means a restriction at the exchanger or a valve. Flow normal, pressure drop normal and temperature high means the tower is not rejecting heat. Record the three numbers before changing anything.

| Reading | Where | Normal |
| Flow | FT-101 | 120 m3/h |
| Pump discharge pressure | Gauge at P-101 discharge | 6.0 to 6.8 bar gauge |
| Pressure drop, E-101 water side | Gauge either side of E-101 | 0.38 bar clean |
| Cold water temperature | Basin or CT-101 outlet | 32 C |
| Hot water temperature | E-101 water outlet | 38 C |
| Process outlet temperature | E-101 process outlet | 34 C |
| Fan speed | VFD-101 display | 30 to 50 Hz |

## 2. Low Cooling Water Flow

| Cause | Check | Action |
| FV-101 not open | Controller output at FIC-101, valve position indicator | Put the loop in manual and stroke the valve, then investigate the loop |
| Suction strainer blocked | Differential across the CT-101 sump strainer, or the pump suction gauge | Clean or replace the 3 mm basket |
| Pump cavitating | Crackling noise, fluctuating discharge pressure, vibration | See section 5 |
| Air in the pump casing | Discharge pressure fluctuating, pump noisy | Vent at the top plug, check the suction line for a high point |
| Impeller or wear ring worn | Discharge pressure low at normal flow, flow high | Check the wear ring clearance, 0.30 to 0.50 mm |
| Valve V-102 partly closed | Valve position indicator | Open to the duty point |
| Control loop in manual at a low output | FIC-101 mode and output | Return to automatic after the fault is cleared |

A flow below 100 m3/h with a normal pump discharge pressure is a restriction downstream of the pump, usually the valve or a blocked exchanger. A flow below 100 m3/h with a low discharge pressure is a pump or suction problem.

## 3. High Cooling Water Temperature

| Cause | Check | Action |
| Fan speed low or fan stopped | VFD-101 display, fan rotation | Restart the fan, check the drive fault code |
| Fan running backwards | Airflow direction at the fan deck | Swap two motor phases, check after any motor work |
| Fill fouled or collapsed | Visual inspection through the access hatch | Clean or replace the fill packs |
| Air recirculation at the inlet | Plume returning to the inlet louvres | Screen the inlet, extend the discharge stack |
| Blowdown failed open | Make-up water meter running continuously | Repair the blowdown valve, check the conductivity probe |
| Wet bulb above design | Ambient wet bulb reading | Reduce the process load, the tower cannot beat its design wet bulb |
| E-101 fouled | Water side pressure drop above 0.60 bar | Clean the water side |

A tower that cannot reach 32 C on a 28 C wet bulb day is at its design limit. A tower that cannot reach 32 C on a 22 C wet bulb day has a fault, and the first check is the fan.

## 4. High Pressure Drop Across E-101

| Cause | Check | Action |
| Water side fouled | Pressure drop above 0.60 bar, outlet temperature rising | Clean in place with 3 percent inhibited sulphamic acid |
| Process side fouled | Process side pressure drop above 0.70 bar | Clean the process side, check the process fluid for solids |
| Plate pack over-tightened | Pack dimension below 638 mm | Measure the pack at four corners, re-set to 638 mm |
| Plate or gasket displaced | Pressure drop step change after a rebuild | Open the pack, check the plate order and the gasket seating |
| Valve V-102 throttled | Valve position, pump discharge pressure high | Open to the duty point |
| Air trapped in the pack | Pressure drop unstable, outlet temperature low | Vent both sides at the top plugs |

A pressure drop that doubles over two to three months is fouling. A pressure drop that doubles overnight is a plate or gasket problem, or an air lock, and it needs the pack opened rather than cleaned.

## 5. Pump Cavitation and Low Suction Pressure

| Cause | Check | Action |
| Sump strainer blocked | Strainer differential, visible debris at the basket | Clean or replace the basket |
| Basin level low | Basin level against the 300 mm mark, make-up valve | Restore the level, repair the float valve |
| Suction valve V-101 partly closed | Valve position indicator | Open fully, never throttle a pump suction |
| Suction line air leak | Air bubbles at the vent, pump noisy at low flow | Tighten the flange, replace the gasket |
| Fluid temperature high | Basin temperature above 35 C | Find the heat source, check the process side |
| NPSH margin lost | Suction pressure below the 3.2 m NPSH requirement at rated flow | Restore the level and the strainer, reduce the flow |

Cavitation destroys the impeller and the seal within days. If cavitation is heard, reduce the flow first, then find the suction restriction. Do not run the pump to see whether it clears.

## 6. Cooling Tower Performance Loss

| Cause | Check | Action |
| Fill scaled | White deposit on the fill, weight of a sample pack | Clean or replace the fill, review the water treatment |
| Fill collapsed | Crushed or sagging packs, visible from the hatch | Replace in complete packs |
| Drift eliminator damaged | Visible plume, wet roof | Refit or replace the eliminator |
| Fan blade pitch changed | Compare blade angle with the setting record | Reset the pitch, one blade at a time |
| Gearbox oil level low or wrong grade | Sight glass, oil viscosity from a sample | Correct the level or the grade |
| Nozzle or distribution blocked | Dry patches on the fill top | Clean the nozzles, flush the distribution headers |
| Fan blade tip clearance excessive | Clearance above 12 mm | Adjust the fan position, check the bearing |

A tower that loses 2 C of cold water temperature over a month with a clean exchanger is a fill or a distribution problem. A tower that loses 2 C in a day is a fan problem.

## 7. Control Loop Instability at FV-101

| Cause | Check | Action |
| Loop in automatic with a hunting valve | Valve stroking continuously, flow oscillating | Put the loop in manual, check the packing and the positioner |
| Water in the instrument air | Regulator bowl, positioner relay | Drain the bowl, replace the filter element |
| Positioner out of calibration | Stroke against a 4 to 20 mA source | Recalibrate zero and span, 25 mm stroke |
| Feedback lever slipped | Indicated position against actual stroke | Re-clamp the lever, recalibrate |
| Flow transmitter drifting | FT-101 reading against a clamp-on or a portable meter | Calibrate or replace the transmitter |
| Proportional band too narrow | Controller tuning record | Reset to 80 percent, integral 12 s, derivative 0 |

A valve that hunts in automatic and is steady in manual is a loop problem. A valve that hunts in both is a valve problem. That one test halves the work.

## 8. Leaks and Cross-Contamination

| Symptom | Cause | Check | Action |
| Drip at the E-101 plate edge | Gasket set or pack dimension | Measure the pack at four corners | Re-set to 638 mm, replace the gasket set if the pack is at the limit |
| Water in the process circuit | Two adjacent gaskets failed, or a holed plate | Pressure test each side separately | Replace the affected plates and gaskets |
| Leak at a flange | Gasket, alignment or torque | Flange gap and alignment | Re-make the joint per PIP-100 |
| Seal leak at P-101 | Flush orifice blocked, or a failed seal | Flush sight glass, seal gland | Clear the orifice, replace the seal if it still drips |
| Basin losing level | Make-up valve, basin lining, or a buried line | Make-up meter, visible wet ground | Repair the valve or the lining, pressure test the line |
| Visible plume at the fan deck | Drift eliminator gap | Inspect the eliminator from the deck | Refit or replace |

A single drip at the seal gland is a flush problem until it is proved otherwise. Check the flush sight glass before ordering a seal.

## 9. When to Escalate

Escalate to the plant engineer rather than repairing on shift when: the process outlet temperature cannot be held below 40 C, the same fault recurs within 30 days, a plate exchanger needs the pack opened, a drive or a motor needs replacing, or the fault involves water quality that affects more than one machine.

Two or more machines on the circuit failing for the same reason is a circuit problem, not a machine problem. The 2026 seal failures on P-101 and the gasket failure on E-101 were both caused by the suspended solids in the circuit, and they were investigated together for that reason. Record the symptom, the confirmed cause, the parts used and the readings in the CMMS so the next investigation starts from evidence rather than from memory.
