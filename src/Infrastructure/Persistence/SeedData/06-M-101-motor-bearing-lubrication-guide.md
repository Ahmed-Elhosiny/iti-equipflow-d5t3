---
title: M-101 Line-1 Drive Motor Maintenance and Bearing Lubrication Guide
type: MaintenanceGuide
equipment: M-101
line: Line-1
version: 1.1
source: EquipTech Plant Documentation Library - OEM Manual Library
format: PDF
synthetic: true
---
# M-101 Line-1 Drive Motor Maintenance and Bearing Lubrication Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide MG-M-101-1.1, revision 1.1. Covers the 45 kW TEFC induction motor tagged M-101, which drives the CV-101 conveyor on Line-1. Applies to M-201 and M-301, which are the same frame and rating. All electrical work requires LOTO-001 at breaker 3B-14.

## 1. Motor Identification

M-101 is a three-phase squirrel cage induction motor, TEFC enclosure, foot mounted, coupled to the conveyor gearbox through a flexible coupling. The nameplate is on the frame at the non-drive end. The asset number is stencilled on the terminal box cover. Confirm the nameplate before ordering any spare part, because the plant also runs 37 kW motors in the same 225 frame.

## 2. Nameplate Data

| Parameter | Value |
| Rated output | 45 kW |
| Voltage | 400 V, 3 phase, 50 Hz |
| Rated speed | 1480 rpm, 4 pole |
| Full load current | 81 A |
| Power factor | 0.86 |
| Efficiency class | IE3 |
| Insulation class | F |
| Enclosure | IP55, TEFC |
| Frame | 225M |
| Duty | S1 continuous |
| Drive end bearing | SKF 6311 C3 |
| Non-drive end bearing | SKF 6309 C3 |

The motor is rated for a maximum ambient of 40 C and an altitude of 1000 m. Above 40 C ambient the output must be derated by 1 % per degree.

## 3. Insulation Resistance Testing

Measure insulation resistance from each phase to earth with a 500 V DC insulation tester, motor isolated and cables disconnected. Record the value and the winding temperature. A dry, healthy motor reads above 100 MOhm. Investigate any value below 100 MOhm. Do not energise a motor below 5 MOhm. Calculate the polarization index by dividing the 10 minute reading by the 1 minute reading; a value below 2.0 indicates moisture or contamination in the winding. Test annually and after any washdown or flooding.

## 4. Bearing Lubrication

Both bearings are grease lubricated for life of the grease, not the bearing. Use 30 g per bearing of NLGI grade 2 polyurea grease, for example Mobil Polyrex EM. Re-grease every 4000 running hours. Remove the drain plug before greasing so old grease can escape, add the charge slowly with the motor running where this is safe, then refit the drain plug.

Over-greasing is the most common cause of motor bearing failure in this plant. Excess grease churns, heats, and pushes past the seals onto the winding. If grease appears at the winding end, stop adding grease and clean the excess. Bearing temperature alarm is 80 C and trip is 90 C measured on the bearing cap.

## 5. Belt and Coupling Checks

CV-101 is driven through a flexible coupling, not a belt. Check the coupling element for wear every 2000 hours and the coupling guard bolts to 22 Nm. Where a belt drive is fitted on other equipment, check belt tension by deflection: 10 mm deflection at the centre of the span for a force of 40 N. Replace belts as a matched set, never singly.

## 6. Terminal Box and Cable Checks

Isolate and lock before opening the terminal box. Check that the cable gland is tight and the gland plate gasket is intact. Confirm the earth conductor is connected and the terminal screws are tight to 4 Nm. Look for discoloured insulation or a burning smell, which indicate a loose connection. Re-torque the terminal nuts to 12 Nm. Refit the cover with the gasket seated; an unsealed terminal box lets in washdown water and causes earth faults.

## 7. Winding Temperature Limits

Winding temperature is monitored by the PTC thermistors embedded in the stator. With class F insulation the permitted winding temperature is 155 C, but the alarm is set at 130 C and the trip at 145 C. A winding that runs above 130 C loses insulation life quickly: every 10 C above the class rating halves the remaining insulation life. High winding temperature with normal current usually means a blocked cooling fan cover or a failed fan.

## 8. Common Failures

| Failure | Early sign | Action |
| Bearing wear | Growling noise, vibration above 4.5 mm/s rms, 1x and 2x peaks | Replace the bearing at the next planned stop |
| Over-greasing | Grease at the winding, bearing cap above 80 C | Purge excess grease, review the greasing quantity |
| Winding earth fault | Insulation resistance falling below 5 MOhm | Do not run, dry out or rewind |
| Loose terminal | Discoloured terminal, intermittent current | Re-terminate and re-torque to 12 Nm |
| Cooling fan failure | Winding above 130 C at normal current | Replace the fan and fan cover |
| Coupling wear | Vibration at 2x running speed | Replace the coupling element |

Any motor that trips three times on overload in one week must be removed from service for inspection. Repeated overload trips usually mean a mechanical fault in the driven equipment, not a motor fault.
