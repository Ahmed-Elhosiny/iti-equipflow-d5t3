---
title: CT-101 Cooling Tower Maintenance Guide
type: MaintenanceGuide
equipment: CT-101
line: Line-1
version: 1.2
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# CT-101 Cooling Tower Maintenance Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide MG-CT-101-1.2, revision 1.2. Covers the induced draught cooling tower tagged CT-101, which rejects the heat picked up by the Line-1 cooling water circuit, including the load from E-101. The tower is a single cell with a gear driven fan and a variable speed drive, VFD-101. Apply LOTO-001 at breaker 3B-21 before any work on the fan, and CSE-001 before any entry into the basin.

## 1. Identification and Function

CT-101 stands on the roof of the Line-1 utility area and serves the Line-1 cooling water circuit. Water returns from E-101 at 38 C, falls through the fill in counterflow to the air, and collects in the basin at 32 C. P-101 draws from the basin sump and delivers 120 m3/h to E-101. The tower is the only heat sink for the Line-1 circuit: if the tower loses performance, the process outlet temperature rises within one shift and the process interlock trips at 45 C.

The tower tag is stencilled on the casing at the access door and on the fan deck handrail post. The fan motor nameplate is on the motor frame inside the fan deck guard, and the gearbox plate is on the gearbox housing.

## 2. Design Data

| Parameter | Value |
| Type | Induced draught, counterflow, single cell |
| Circulating water flow | 120 m3/h |
| Hot water temperature | 38 C |
| Cold water temperature | 32 C |
| Range | 6 C |
| Design wet bulb temperature | 28 C |
| Approach | 4 C |
| Heat rejection | 830 kW |
| Evaporation loss | 1.3 m3/h at design |
| Drift loss | 0.02 percent of flow |
| Basin volume | 14 m3 |
| Basin working level | 300 mm above the outlet sump floor |
| Fill | PVC film fill, 12 mm spacing, 1.2 m pack height |
| Drift eliminator | Two pass PVC, 0.001 percent |
| Fan | 4.5 m diameter, 6 blades, aluminium |
| Fan speed at design | 329 rpm |
| Gearbox ratio | 4.5 to 1 |
| Fan motor | 18.5 kW, 400 V, 35 A, 1475 rpm |
| Fan control | VFD-101, 30 to 50 Hz |
| Make-up water | Mains supply through a float valve and meter |
| Blowdown | Automatic, by conductivity |

The design wet bulb for this site is 28 C and the tower is sized for it. On a day above 32 C wet bulb the cold water temperature will not reach 32 C and the process will run warmer. This is a design limitation, not a fault, and the correct response is to reduce process load, not to raise the fan speed above 50 Hz.

## 3. Fan Drive and VFD Operation

The fan is driven through a right angle spiral bevel gearbox with an oil bath. The gearbox oil is ISO VG 220 mineral gear oil, 6 litres, changed at 4000 running hours or 12 months. The oil level is checked at the sight glass on the gearbox side with the fan stopped. A gearbox that runs above 90 C, or that shows a rising vibration at the fan bearing, must be taken out of service for inspection.

| Parameter | Normal | Alarm | Action |
| Gearbox oil temperature | below 75 C | 90 C | Stop the fan, check oil level and cooler |
| Fan vibration, mm/s rms | below 2.8 | 4.5 | Balance or bearing inspection |
| Motor current at 50 Hz | 33 to 35 A | 38 A | Check blade pitch, bearing drag, airflow restriction |
| VFD speed range | 30 to 50 Hz | below 30 Hz | Do not run below 30 Hz: the gearbox oil will not circulate |
| Gearbox oil change | 4000 h or 12 months | - | Drain hot, refill 6 litres |

VFD-101 is set to a 30 second ramp on both acceleration and deceleration. Never remove the fan from the drive while the fan is turning: a fan that is coasting can turn the gearbox and the motor backwards and the drive will trip on overcurrent when it restarts. If the drive trips, wait for the fan to stop completely, at least 4 minutes, before resetting.

## 4. Water Treatment and Cycles of Concentration

The tower is the plant's largest consumer of make-up water and its largest source of water borne fouling. Water quality is controlled by blowdown, which holds the conductivity at 800 microsiemens per centimetre, and by a chemical programme dosed into the basin.

| Parameter | Limit | Frequency |
| Conductivity | 800 microsiemens per cm, blowdown above 900 | Continuous, logged daily |
| pH | 7.5 to 8.5 | Daily |
| Suspended solids | below 100 mg/l | Weekly |
| Total hardness as calcium carbonate | below 400 mg/l | Weekly |
| Chloride | below 250 mg/l | Weekly |
| Biological count | below 10000 colony forming units per ml | Monthly |
| Corrosion coupon rate | below 0.1 mm per year | Quarterly |

Suspended solids above 500 mg/l in the circuit are outside the design basis for P-101 and E-101 and are a maintenance escalation, not a treatment adjustment. The basin silt is the source: it passes through the pump, through the seal flush orifice and into the exchanger. Clean the basin at the interval in section 5 and report any reading above 300 mg/l to the plant engineer.

## 5. Basin, Fill and Drift Eliminator Inspection

The basin is a confined space and entry requires CSE-001. The usual work is done without entry, from the access hatch, using a suction hose.

| Interval | Task |
| Weekly | Remove floating debris, check the make-up float valve, check the overflow is clear, skim the basin surface |
| Monthly | Check the sump strainer, clean if more than half blocked, check the basin level against the mark |
| Quarterly | Inspect the fill for scale, algae and collapsed packs, inspect the drift eliminator for gaps, clean the basin silt |
| Annually | Drain and clean the basin, inspect the basin lining, inspect the fan blades and the fan deck structure |

The sump strainer is a 3 mm mesh basket and it is the last barrier before the pump. A torn strainer passes debris into the P-101 suction line and from there into the seal flush orifice. Replace the basket rather than patching it.

Fill that has scaled or collapsed reduces the contact area and shows as a rising approach temperature with a clean exchanger. Fill that has been crushed by someone standing on it cannot be repaired and must be replaced in complete packs. The drift eliminator must sit without gaps: a gap of 50 mm at one end of the eliminator passes a visible plume and wets the roof and the fan deck handrail.

## 6. Shutdown, Layup and Restart

For a shutdown of less than 7 days, keep the basin full and run the fan at 30 Hz for 30 minutes each day to keep the fill wet. For a longer shutdown, drain the basin, the pump suction line and the exchanger water side, clean the silt, and leave the basin access hatch open for ventilation with a temporary cover over the opening.

Restart after layup: fill the basin to the working level, open the make-up valve, confirm the strainer is fitted, prime P-101 and start the fan before the pump. The fan must run before the water is circulated, otherwise the first water over dry fill evaporates without cooling and the cold water temperature climbs for the first hour. Confirm the fan direction of rotation on the first start after any motor or drive work: a fan running backwards moves air but delivers about 40 percent of the design flow.

## 7. Condition Monitoring and Limits

| Measurement | Point | Interval | Normal band |
| Fan bearing vibration | Fan deck, drive end and non-drive end, horizontal and vertical | Monthly | below 2.8 mm/s rms |
| Gearbox vibration | Gearbox input and output bearing caps | Monthly | below 2.8 mm/s rms |
| Gearbox oil temperature | Gearbox sump thermometer | Weekly | below 75 C |
| Motor winding temperature | VFD-101 display | Daily | below 130 C |
| Fan blade tip clearance | Measured at the fan ring | Annually | 8 to 12 mm |
| Basin level | Sight glass or float mark | Daily | 300 mm working |

A fan that develops a 1x vibration peak with a rising trend is out of balance, usually from a lost balance weight or a cracked blade root. Do not continue to run a fan with a visible crack at a blade root: stop the fan, lock out at 3B-21, and call the plant engineer.

## 8. Common Faults

| Fault | Cause | Check | Fix |
| Cold water temperature high | Fan speed low, fill fouled, air recirculation | VFD output frequency, fill condition, plume recirculation at the inlet louvres | Restore fan speed, clean or replace fill, screen the air inlet |
| Fan vibration high | Blade out of balance, bearing wear, ice or debris on a blade | Vibration spectrum, visual inspection through the fan guard | Clean and balance the fan, replace the bearing |
| Motor current high | Blade pitch changed, bearing drag, drive fault | Compare with the last month at the same speed | Reset the blade pitch, replace the bearing, check the drive |
| Gearbox oil overheating | Low oil, wrong oil grade, blocked breather | Oil level at the sight glass, oil condition | Top up or change the oil, clean the breather |
| Visible plume at the deck | Drift eliminator gap or damage | Inspect the eliminator packs from the fan deck | Refit or replace the eliminator |
| Water level falling | Make-up valve stuck, float arm bent, leak in the basin | Float valve position, basin lining | Repair the valve, repair the lining |
| Algae in the basin | Biocide dosing stopped, sunlight on the basin | Dosing pump stroke, basin cover condition | Restore dosing, fit the basin cover |

## 9. Safety

Work on the fan deck is work at height under WAH-001: the handrail is 1.1 m with a mid rail, and the fan deck access ladder is a fixed cage ladder. Never climb the fan deck without a second person on site and a radio. The fan must be locked out at 3B-21 and the fan must be proved stationary before the guard is opened, because a fan in a natural draught can turn slowly for several minutes after the drive is isolated.

Basin entry is a confined space under CSE-001. The basin is 2.1 m deep and the ladder is the only way out. Water treatment chemicals are corrosive and are handled in the PPE specified in PPE-001, with a face shield and chemical gloves as a minimum for any transfer of concentrate.
