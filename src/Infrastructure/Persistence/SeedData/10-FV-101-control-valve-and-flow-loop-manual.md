---
title: FV-101 Control Valve and Flow Control Loop Manual
type: EquipmentManual
equipment: FV-101
line: Line-1
version: 1.3
source: EquipTech Plant Documentation Library - OEM Manual Library
format: PDF
synthetic: true
---
# FV-101 Control Valve and Flow Control Loop Manual

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Document CV-80-GL-IOM, revision 1.3, effective 2026-02-01. Applies to the pneumatically actuated control valve tagged FV-101 on Line-1, which modulates cooling water flow through E-101 under the control of loop FIC-101. Valves FV-201 and FV-301 are the same body and trim and use this manual.

## 1. Scope and Identification

FV-101 is a DN 80 two-way globe valve with an equal percentage trim, a bolted bonnet, a graphite packing set and a spring-return diaphragm actuator. The actuator carries an electro-pneumatic positioner that takes a 4 to 20 mA signal from the Line-1 control system. The valve is installed in the cooling water return line from E-101 to CT-101, where the pressure is about 5.9 bar gauge upstream: 6.4 bar at the P-101 discharge less 0.38 bar through the exchanger and about 0.1 bar in the line. Downstream of the valve the pressure is about 0.5 bar at the tower inlet.

The valve tag is on a stainless plate fixed to the yoke. The body carries the size, the material, the pressure class and the flow direction arrow. The arrow points in the direction of flow and the valve must not be installed against it: a globe valve fitted backwards has an unstable trim and will hunt under automatic control.

## 2. Valve and Actuator Data

| Parameter | Value |
| Body size and type | DN 80, globe, bolted bonnet |
| Body material | Cast carbon steel, WCB |
| Pressure class | PN 16 |
| Trim | Equal percentage, 316 stainless steel plug and seat |
| Rated Cv | 100 |
| Rangeability | 50 to 1 |
| Leakage class | Class IV, 0.01 percent of rated Cv |
| Flow characteristic | Equal percentage |
| Stroke | 25 mm |
| Actuator | Spring return diaphragm, 350 cm2 |
| Action | Air to close, spring to open |
| Bench set | 0.9 to 1.8 bar |
| Positioner input | 4 to 20 mA, two wire |
| Positioner air supply | 6 bar, dry, oil free |
| Packing | Graphite, live loaded |
| Maximum differential pressure | 10 bar |
| Service | Cooling water, 38 C, 5.9 bar upstream, 0.5 bar downstream |

The valve is air to close and spring to open. On loss of instrument air the valve opens fully and cooling water flow through E-101 goes to maximum. This is deliberate: the process side is protected by more cooling, not less. Any change to the fail action requires a management of change approval from the plant engineer.

## 3. Positioner and Signal Path

The positioner compares the 4 to 20 mA demand with the actual stem position taken from a feedback lever on the stem clamp, and it adjusts the air pressure to the actuator diaphragm until the two agree. The signal path from the control system is: controller output, marshalling cabinet terminal, single pair screened cable, field junction box JB-3B-07, positioner terminals plus and minus.

| Signal | Range | Terminals |
| Controller output to positioner | 4 to 20 mA, 24 V DC loop | JB-3B-07, terminals 5 and 6 |
| Position feedback to control system | 4 to 20 mA | JB-3B-07, terminals 7 and 8 |
| Air supply to filter regulator | 6 bar | 1/4 inch tube, regulator on yoke |
| Actuator diaphragm | 0 to 2.4 bar | Positioner output port |

The loop is powered from the control system 24 V DC supply and is not fused in the field. A short circuit at the positioner will drop the whole analogue card, so always isolate the card before working on the field wiring. Screen the cable at the marshalling cabinet end only, and never earth both ends: a double earth puts a circulating current on the screen that shows up as a 1 to 2 percent valve hunt.

## 4. Instrument Air Requirements

The positioner needs clean, dry air at 6 bar. Plant instrument air is supplied from C-101 through the dryer AD-101 and the receiver AR-101, and the header pressure at the Line-1 take-off is normally 6.5 bar. The local filter regulator is set to 6.0 bar and carries a 5 micron element.

| Parameter | Requirement |
| Supply pressure | 6.0 bar at the positioner inlet |
| Minimum supply for full stroke | 4.5 bar |
| Dew point | 3 C at 7 bar |
| Oil content | below 0.1 mg/m3 |
| Filtration | 5 micron at the regulator |
| Air consumption, steady state | 0.6 Nm3/h |
| Air consumption, full stroke | 4.0 Nm3/h transient |

Water in the instrument air is the most common cause of a sticky positioner on this plant. Water collects in the regulator bowl and in the positioner relay, and the valve starts to step in 2 to 3 percent increments instead of moving smoothly. Drain the regulator bowl at every weekly route and replace the element at 12 months.

## 5. Loop Description: FIC-101

Loop FIC-101 controls cooling water flow through E-101. The flow transmitter FT-101 is an electromagnetic flowmeter in the DN 100 water inlet line, ranged 0 to 150 m3/h, with a 4 to 20 mA output. The controller sits in the Line-1 control system and its output drives FV-101.

| Loop element | Tag | Range | Notes |
| Flow transmitter | FT-101 | 0 to 150 m3/h | Electromagnetic, DN 100, 4 to 20 mA |
| Controller | FIC-101 | 0 to 150 m3/h | PID, auto or manual, output 0 to 100 percent |
| Final element | FV-101 | Cv 100, equal percentage, about 83 percent open at duty | Air to close, spring to open |
| Set point, normal | 120 m3/h | - | Fixed from the operating sheet |
| Controller action | Reverse | - | Output falls as flow rises above set point |

Starting settings for the loop after any tuning change are proportional band 80 percent, integral 12 seconds and derivative 0. A proportional band narrower than 40 percent with a 25 mm stroke actuator will cycle the valve and wear the packing. Put the loop in manual before stroking the valve from the control system, and confirm the valve position on the local indicator before returning the loop to automatic.

## 6. Calibration Procedure

1. Notify the panel operator and put FIC-101 in manual at 0 percent output.
2. Close the positioner supply isolation and confirm the valve moves to the spring fail position, fully open.
3. Fit a calibrated pressure gauge on the actuator supply and a 4 to 20 mA loop calibrator in place of the control signal.
4. Set the regulator to 6.0 bar and open the positioner supply isolation.
5. Apply 4 mA and set the positioner zero until the stem is at the closed seat, then apply 20 mA and set the span until the stroke is 25 mm on the scale.
6. Check at 25, 50 and 75 percent. Linearity must be within 1 percent of stroke and hysteresis within 0.5 percent.
7. Check the position feedback: 4 mA at closed and 20 mA at open, within 0.2 mA.
8. Remove the calibrator, restore the control signal, and confirm the valve follows the demand in manual at 0, 50 and 100 percent.
9. Return the loop to automatic, confirm the flow settles at 120 m3/h within 2 minutes, and record the calibration on the work order.

Never adjust the stem clamp or the feedback lever while the loop is in automatic. The positioner will drive to the end of the stroke trying to close a gap that the lever has moved.

## 7. Failure Modes and Diagnostics

| Symptom | Likely cause | Check | Fix |
| Valve does not move | No air supply, or positioner relay blocked | Gauge at regulator, air at the diaphragm port | Restore supply, clean or replace the relay |
| Valve hunts continuously | Packing too tight, or double earthed screen | Friction test in manual, screen earth at cabinet only | Re-tension packing to a light drag, remove the second earth |
| Valve steps in 2 percent increments | Water in the positioner or a sticking spool | Drain the regulator bowl, check the relay | Dry the air, replace the filter element |
| Valve will not close fully | Trim erosion, or debris on the seat | Stroke in manual and listen for flow | Clean the seat, replace the trim |
| Position feedback wrong | Feedback lever slipped on the stem clamp | Compare local stroke with the indicated position | Re-clamp the lever and recalibrate |
| Actuator diaphragm leaking | Diaphragm perished, air at the vent | Soap test on the diaphragm case | Replace the diaphragm |
| Gland leak | Packing worn or not live loaded | Visible drip at the yoke | Re-tension the packing, replace if it still leaks |

A valve that fails to a fully open position when the air is lost is working as designed. If an operator reports that the cooling water flow went to maximum for no reason, check the instrument air header pressure before investigating the valve.

## 8. Spare Parts and Recommended Stock

| Part | Part number | Quantity held |
| Positioner, complete | PS-EP5-24 | 1 |
| Positioner relay | PS-EP5-RLY | 2 |
| Actuator diaphragm, 350 cm2 | AD-350-NBR | 2 |
| Packing set, graphite | PK-DN80-GR | 2 |
| Plug and seat trim set, Cv 100 | TR-DN80-EQ100 | 1 |
| Filter regulator with element | FR-6B-5M | 2 |
| Stem position indicator scale | SI-DN80 | 1 |

Only OEM trim is approved. A non-OEM plug changes the Cv and the equal percentage characteristic, and the loop will not hold 120 m3/h at the same stem position.
