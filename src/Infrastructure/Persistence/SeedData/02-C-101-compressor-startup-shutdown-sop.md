---
title: C-101 Rotary Screw Compressor Start-Up and Shutdown SOP
type: SOP
equipment: C-101
line: Line-1
version: 1.4
source: EquipTech Plant Documentation Library - Operating Procedures
format: PDF
synthetic: true
---
# C-101 Rotary Screw Compressor Start-Up and Shutdown SOP

*Synthetic sample document for a demo project, modelled on real procedures. Not an approved plant procedure and not for use on live equipment.*

Procedure SOP-C-101-01, revision 1.4. Applies to the oil-flooded rotary screw air compressor tagged C-101 on Line-1. Applies equally to C-201 and C-301, which are the same model. Owner: Line-1 maintenance supervisor. Review cycle: 12 months.

## 1. Purpose and Scope

This procedure defines the safe start-up and shutdown of C-101, the Line-1 compressed air supply. It covers the daily start, the routine stop at end of shift, and the extended shutdown for maintenance. It does not cover maintenance tasks, which are governed by the PM schedule, or electrical isolation, which is governed by LOTO-001.

## 2. Prerequisites and Permits

Before starting, the operator must hold a valid shift handover and confirm that no LOTO-001 lock is applied to breaker 4A-07. The compressor must be at ambient temperature or the oil must be within 5 C of ambient before the first start after an oil change. A hot start immediately after an oil change will trip on high discharge temperature.

## 3. Machine Data

| Parameter | Value |
| Model | Oil-flooded rotary screw, single stage |
| Rated motor power | 45 kW |
| Full load current | 82 A at 400 V |
| Rated working pressure | 7.5 bar gauge |
| Free air delivery | 7.2 m3/min |
| Oil charge | 28 litres |
| Cooling | Air cooled, ambient limit 45 C |
| Discharge temperature, normal | 75 to 95 C |
| Discharge temperature alarm | 105 C |
| Discharge temperature trip | 110 C |
| Oil change interval | 4000 hours or 12 months |
| Oil separator element | 4000 hours |
| Air intake filter | 2000 hours |
| Oil filter | 2000 hours |

## 4. Pre-Start Checks

1. Check the oil level in the sight glass. It must sit between the two marks while the machine is stopped. Top up with the approved lubricant only, never mix brands.
2. Drain condensate from the receiver and from the separator trap. Open the drain valve slowly until only air escapes, then close it.
3. Confirm the air intake filter restriction indicator is in the green zone. A red indicator means the filter must be replaced before start.
4. Confirm the discharge isolation valve is fully open. Starting against a closed discharge valve will trip the machine on overpressure within seconds.
5. Check that the cooling air path is clear and that the cooler fins are free of dust.
6. Confirm the control panel shows no active fault and the emergency stop is released.

## 5. Start-Up Sequence

1. Close the local isolator and confirm the control panel powers up.
2. Select the local control mode.
3. Press start. The inlet valve opens and the machine loads automatically.
4. Watch the discharge pressure rise. It should reach 7.5 bar gauge within 30 seconds at the current air demand.
5. Check discharge temperature. It should stabilise between 75 C and 95 C within 5 minutes.
6. Listen and look for air or oil leaks at the separator, hoses and couplings.
7. Confirm the machine unloads when the receiver reaches the set pressure and reloads when pressure falls by 1.0 bar.
8. Record start time, discharge pressure, discharge temperature and running hours in the compressor log.

If the machine trips on high discharge temperature during the first 5 minutes, stop and investigate the oil level, the oil cooler and the thermostatic valve before restarting. Do not restart more than twice in an hour.

## 6. Normal Running Parameters

| Parameter | Normal band | Alarm | Trip |
| Discharge pressure | 6.5 to 7.5 bar gauge | 8.0 bar | 8.5 bar |
| Discharge temperature | 75 to 95 C | 105 C | 110 C |
| Oil pressure | 3.0 to 5.0 bar above discharge | - | - |
| Motor current | 45 to 75 A | 82 A | 90 A |
| Separator differential pressure | below 1.0 bar | 1.4 bar | - |

A separator differential pressure above 1.4 bar means the separator element is blocked and must be replaced. A blocked separator raises oil carry-over into the air line and can cause oil to appear in the plant air dryers.

## 7. Shutdown Sequence

1. Press stop on the control panel. The machine unloads and runs unloaded for about 20 seconds to cool, then stops.
2. Do not isolate the electrical supply immediately after a stop. The cooling fan and oil pump must run through the unloaded period.
3. Close the discharge isolation valve only if the machine will be isolated for maintenance.
4. Drain condensate from the receiver at the end of the shift.
5. Record the stop time and running hours.

For a shutdown longer than 7 days, run the machine for 30 minutes each week to distribute oil over the rotors and prevent internal corrosion.

## 8. Emergency Shutdown

Press the red emergency stop immediately if any of the following occurs: oil mist or smoke from the enclosure, a sudden loud mechanical noise, oil spraying from a hose, or a discharge pressure that keeps rising after the machine unloads. After an emergency stop, do not restart until the fault has been found and cleared, and apply LOTO-001 if any panel must be opened.

## 9. Post-Shutdown Actions and Records

Record the following in the compressor log at every stop: date, time, running hours, discharge pressure, discharge temperature, oil level, and any abnormal observation. Report any trip to the line supervisor the same shift. Trips are counted and reviewed weekly; more than two trips on the same machine in a week is a maintenance escalation trigger.
