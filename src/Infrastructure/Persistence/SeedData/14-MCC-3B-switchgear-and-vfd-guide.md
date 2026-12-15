---
title: MCC 3B Switchgear and VFD-101 Electrical Guide
type: EquipmentManual
equipment: VFD-101
line: Line-1
version: 1.5
source: EquipTech Plant Documentation Library - OEM Manual Library
format: PDF
synthetic: true
---
# MCC 3B Switchgear and VFD-101 Electrical Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Document SW-MCC3B-IOM, revision 1.5, effective 2026-03-01. Applies to the Line-1 motor control centre MCC 3B and to the variable speed drive VFD-101, which controls the CT-101 cooling tower fan. All work described here requires LOTO-001 at the named breaker.

## 1. Scope and Identification

MCC 3B is a floor standing, form 3b, 400 V motor control centre in the Line-1 substation. It has a 630 A air circuit breaker incomer, a copper busbar rated 630 A, and 12 outgoing ways. The board feeds the Line-1 pump P-101, the conveyor drive motor M-101, the cooling tower fan drive VFD-101 and the line lighting and small power board. The board is fed from transformer T-3, 1000 kVA, 11 kV to 400 V, through a 630 A cable.

VFD-101 is a wall mounted drive inside the MCC 3B enclosure, fed from way 3B-21 and feeding the CT-101 fan motor. Its tag is on the drive front cover, together with the type code, the rated output current and the firmware version. Read the firmware version before ordering a replacement drive: a parameter set from a different firmware major version will not load.

## 2. MCC 3B Configuration

| Way | Duty | Device | Setting | Cable |
| 3B-01 | Incomer from T-3 | Air circuit breaker, 630 A | 630 A, 25 kA | 4 x 185 mm2 per phase |
| 3B-04 | Spare | MCCB 100 A | 63 A | - |
| 3B-08 | Line-1 lighting board | MCCB 63 A | 40 A | 4 x 16 mm2 |
| 3B-12 | P-101 pump motor | MPCB 90 A frame | 85 A, class 10 | 4 x 35 mm2 |
| 3B-14 | M-101 conveyor drive motor | MPCB 100 A frame | 85 A, class 10 | 4 x 35 mm2 |
| 3B-16 | Spare | MCCB 63 A | 40 A | - |
| 3B-18 | Line-1 small power | RCBO 40 A, 30 mA | 32 A | 4 x 10 mm2 |
| 3B-21 | VFD-101, CT-101 fan | MCCB 63 A | 50 A | 4 x 16 mm2 |
| 3B-24 | Spare | MCCB 63 A | 40 A | - |

The board is rated for a prospective short circuit current of 25 kA for 1 second. Only breakers with a certified breaking capacity of 25 kA or higher may be fitted. A domestic miniature circuit breaker fitted as a replacement is a serious safety defect and must be replaced the same day.

Breaker numbers are stencilled on the door and on the one line diagram in the Line-1 substation. Where the stencil and the diagram disagree, stop and call the plant electrician. Never guess a breaker number.

## 3. Protection Settings and Testing

| Protection | Setting | Notes |
| Incomer long time delay | 630 A, 1.0 | Set to the cable rating, not the transformer rating |
| Incomer short time delay | 6 times, 0.2 s | Coordinated with the upstream 11 kV relay |
| Incomer earth fault | 100 A, 0.5 s | Residual connection on the incomer |
| Motor MPCB magnetic trip | 13 times full load current | Fixed on the MPCB |
| Motor MPCB thermal | Class 10, set to motor full load current | P-101 at 85 A, M-101 at 85 A |
| VFD way 3B-21 | 50 A thermal magnetic | Chosen for the drive input current, not the motor current |

Test the earth fault protection annually by primary injection, and test the incomer trip by secondary injection. Record the test results, the instrument serial numbers and the calibration dates. A board that has not been tested in the last 12 months is an audit finding under the electrical maintenance programme.

## 4. VFD-101 Data

| Parameter | Value |
| Type | Wall mounted, 3 phase in, 3 phase out, sensorless vector |
| Rated input | 400 V, 50 Hz, 3 phase |
| Rated output | 22 kW heavy duty, 42 A |
| Motor | 18.5 kW, 400 V, 35 A, 1475 rpm, 4 pole |
| Overload capability | 150 percent for 60 s |
| Carrier frequency, default | 4 kHz |
| Control mode | Sensorless vector, open loop |
| Speed reference | Keypad or 4 to 20 mA from the control system |
| Minimum frequency | 30 Hz |
| Maximum frequency | 50 Hz |
| Acceleration ramp | 30 s |
| Deceleration ramp | 30 s |
| Ambient limit | 40 C without derating, 50 C with derating |
| Enclosure | IP21, mounted inside the MCC enclosure |
| EMC filter | Integrated, category C2 |

The drive is set for 30 to 50 Hz and the lower limit is a mechanical limit, not an energy saving choice. Below 30 Hz the CT-101 gearbox oil pump ring does not circulate oil to the upper bearing and the gearbox will fail. Anyone who changes the minimum frequency is changing the life of the gearbox.

## 5. VFD Parameter Set

| Parameter | Value | Meaning |
| Motor rated power | 18.5 kW | Must match the nameplate |
| Motor rated current | 35 A | Must match the nameplate |
| Motor rated speed | 1475 rpm | Used for the vector model |
| Motor rated frequency | 50 Hz | - |
| Minimum frequency | 30 Hz | Protects the gearbox |
| Maximum frequency | 50 Hz | Fan design limit |
| Acceleration time | 30 s | Protects the fan and the gearbox |
| Deceleration time | 30 s | Prevents regeneration overvoltage |
| Overvoltage controller | Enabled | Prevents a trip on a fast stop |
| Undervoltage trip | 320 V | Default |
| Carrier frequency | 4 kHz | Above 4 kHz the drive derates |
| Stall protection | Enabled, 35 A | Protects the fan if it jams |
| Earth fault protection | Enabled | Trips on 10 percent imbalance |

Keep a printed copy of the parameter set inside the drive enclosure door and a copy in the CMMS against VFD-101. After any drive replacement, load the parameter set from the printed copy, not from memory, and record the firmware version on the work order.

## 6. Cable, Earthing and Interference

| Item | Requirement |
| Motor cable | Screened, 4 x 16 mm2, screen earthed both ends |
| Motor cable length | 45 m, within the drive limit of 100 m screened |
| Control cable | Screened twisted pair, separated 300 mm from the motor cable |
| Earth conductor | 16 mm2, bonded to the drive earth bar and the motor frame |
| Earth electrode resistance | below 4 ohm at the substation earth bar |
| Insulation resistance, motor | above 100 MOhm at 500 V, cables disconnected |

A drive that trips intermittently on overcurrent with a good motor is usually suffering from a poor screen bond at the motor end. Re-terminate the screen with a metal gland, not a plastic one, and bond the screen to the motor frame with a separate braid. Never use the screen as the only earth conductor.

## 7. Isolation and Safe Working

Isolation of VFD-101 is at breaker 3B-21. After opening 3B-21, wait at least 5 minutes before opening the drive cover: the DC bus capacitors hold a lethal charge and the drive has no automatic discharge indicator on this model. Measure the DC bus at the terminals with a CAT III 600 V meter and confirm below 50 V before touching anything inside.

| Step | Action |
| 1 | Notify the panel operator and stop the fan from the control system |
| 2 | Open breaker 3B-21 and apply the personal lock and tag per LOTO-001 |
| 3 | Wait 5 minutes, then measure the DC bus at the drive terminals |
| 4 | Confirm below 50 V DC, and confirm 0 V on the incoming terminals at the load side of 3B-21 |
| 5 | Prove the meter on a known live source before and after the test |
| 6 | Only then open the drive cover or disconnect the motor cable |

Arc flash clothing rated for the board's incident energy, an insulated tool set and a face shield are the minimum for any work at the load side of an open breaker. Work in the MCC 3B enclosure is done with the board dead, not live, unless the plant engineer has issued a live work permit.

## 8. Fault Codes and Diagnostics

| Fault | Meaning | Likely cause | Action |
| F0001 | Overcurrent | Fan jammed, motor insulation failure, wrong parameter | Check the fan turns freely, megger the motor, check the motor data |
| F0002 | DC overvoltage | Deceleration too fast, fan regenerating | Increase the deceleration time, enable the overvoltage controller |
| F0003 | Undervoltage | Supply dip, loose terminal, blown fuse | Check the supply at 3B-21, check the terminals |
| F0004 | Drive overtemperature | Heatsink blocked, ambient above 40 C, carrier too high | Clean the heatsink, reduce the carrier, check the enclosure fans |
| F0006 | Earth fault | Motor winding to earth, damaged cable | Megger the motor and the cable, inspect the gland |
| F0008 | Motor stall | Fan jammed, gearbox seized | Free the fan, check the gearbox by hand |
| F0016 | Motor overtemperature | Fan blocked, bearing drag, wrong motor model | Check the airflow, replace the bearing |

Reset a fault once and record it. A drive that trips three times in one week on the same fault is not a nuisance trip: take it out of service and find the cause. Each trip is recorded against VFD-101 in the CMMS with the fault code, the speed at the time and the ambient temperature.

## 9. Spare Parts and Testing

| Part | Part number | Quantity held |
| Complete drive, 22 kW | VFD-22-400-IP21 | 1 |
| Drive cooling fan | VFD-22-FAN | 2 |
| Control board | VFD-22-CTRL | 1 |
| MCCB, 63 A, 25 kA | MCCB-63-25 | 2 |
| MPCB, 100 A frame | MPCB-100-25 | 1 |
| Contact kit for 3B-01 | ACB-630-CONTACT | 1 set |
| Earth bar link | EB-LINK-16 | 2 |

Test the drive annually: measure the insulation resistance of the motor and the cable, record the DC bus ripple, verify the trip settings against the parameter set, and record the drive running hours. Keep a spare drive on site: the lead time on a replacement is 8 weeks and the CT-101 fan cannot run without it.
