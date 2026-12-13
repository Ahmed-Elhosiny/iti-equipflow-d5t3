---
title: P-101 Centrifugal Pump Operation and Maintenance Manual
type: EquipmentManual
equipment: P-101
line: Line-1
version: 3.2
source: EquipTech Plant Documentation Library - OEM Manual Library
format: PDF
synthetic: true
---
# P-101 Centrifugal Pump Operation and Maintenance Manual

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Document CP-80-200-IOM, revision 3.2, effective 2026-01-01. Applies to the end-suction centrifugal pump tagged P-101 on Line-1, serial number SN-P-101-001. Pumps P-201 (Line-2) and P-301 (Line-3) are the same OEM model and use this manual, differing only in serial number and installation date.

## 1. Scope and Identification

P-101 is an OEM model CP-80-200 single-stage end-suction centrifugal pump, close-coupled to a 45 kW TEFC induction motor. It transfers process cooling water from the Line-1 sump to the plate heat exchanger. The pump is identified by its tag plate on the bearing bracket and by the asset number in the CMMS. Rotation is clockwise when viewed from the drive end.

## 2. Design Specifications

| Parameter | Value |
| Rated flow | 120 m3/h |
| Rated head | 65 m |
| Shut-off head | 78 m |
| Rated speed | 2950 rpm |
| Motor rated power | 45 kW |
| Efficiency at best efficiency point | 74 % |
| NPSH required at rated flow | 3.2 m |
| Minimum continuous flow | 36 m3/h (30 % of best efficiency point) |
| Suction flange | DN 80, PN 16 |
| Discharge flange | DN 50, PN 16 |
| Maximum casing pressure | 16 bar at 120 C |
| Maximum fluid temperature | 120 C |
| Impeller diameter | 210 mm |

Rated discharge pressure at the duty point is 6.4 bar gauge. Do not operate the pump above 16 bar casing pressure or 120 C fluid temperature. The pump is not rated for thermal shock greater than 30 C per minute.

## 3. Materials of Construction

| Component | Material | Standard |
| Casing | Cast iron | EN-GJL-250 |
| Impeller | Bronze | CC480K (CuSn10) |
| Shaft | Stainless steel | 1.4021 (AISI 420) |
| Shaft sleeve | Stainless steel | 1.4571 |
| Wear rings | Bronze | CC480K |
| Casing gasket | PTFE-bound aramid fibre, 2 mm | - |
| Baseplate | Fabricated steel, epoxy coated | - |

Bronze impellers are not suitable for abrasive slurries. If the pumped fluid contains more than 500 mg/l of suspended solids, contact the plant engineer before running P-101.

## 4. Bearings and Lubrication

Both bearing positions use SKF 6309 C3 deep groove ball bearings (45 mm bore, 100 mm outside diameter, 25 mm width). The C3 suffix means increased internal clearance, which is required because the inner ring runs warmer than the outer ring.

Lubricant is NLGI grade 2 lithium-complex EP grease, for example Mobil XHP 222 or Shell Gadus S2 V220. Charge 25 g per bearing. Re-grease every 2000 running hours or every 6 months, whichever comes first.

Do not fill the bearing housing more than 40 % of its free volume. Over-greasing raises churning losses and is the most common cause of a bearing housing that runs hot. Bearing housing temperature alarm is 80 C and trip is 90 C, measured on the housing surface at the drive end.

## 5. Mechanical Seal and Seal Flush

P-101 uses a single mechanical seal, John Crane Type 21, sized for a 45 mm shaft. Seal faces are carbon against silicon carbide, with FKM elastomers. The seal is flushed to API 682 Plan 11: a line from the pump discharge passes through a 3.0 mm orifice and enters the seal chamber.

The flush orifice must be checked for blockage at every 2000 hour service. A blocked orifice causes the seal faces to run dry, which destroys them within seconds. Never run the pump dry, and never run it with the suction valve closed, even briefly: the seal depends on pumped liquid for cooling.

## 6. Alignment and Coupling

Laser alignment is mandatory after any re-installation, baseplate work or motor replacement. Acceptable residual misalignment is 0.05 mm maximum parallel offset and 0.03 mm per 100 mm maximum angular misalignment. Check alignment hot as well as cold when the fluid temperature exceeds 80 C.

The coupling is an elastomeric sleeve coupling with a 100 mm spacer. Coupling gap is 3.0 mm plus or minus 0.5 mm. Replace the coupling element if cracks, glazing or permanent set are visible, and never run the pump with the coupling guard removed.

## 7. Torque Specifications

| Fastener | Size and grade | Torque |
| Casing and volute bolts | M16, 8.8 | 190 Nm |
| Bearing housing to bracket | M10, 8.8 | 45 Nm |
| Seal gland nuts | M10, A2-70 | 45 Nm |
| Baseplate anchor bolts | M20, 8.8 | 400 Nm |
| Coupling guard bolts | M8, 8.8 | 22 Nm |
| Suction flange DN 80 | M16, 8.8 | 120 Nm |
| Discharge flange DN 50 | M16, 8.8 | 120 Nm |

Tighten casing bolts in a star pattern in three passes at 60 Nm, 130 Nm and finally 190 Nm. Tighten seal gland nuts in a cross pattern in two passes. Torque values are for lightly oiled threads. Replace any fastener that has been over-torqued, because the thread will have yielded.

## 8. Start-Up Procedure

1. Confirm the lockout has been removed and the work permit is closed.
2. Open the seal flush isolation valve fully and confirm flow through the sight glass.
3. Open the suction valve fully. Never throttle the suction side of a centrifugal pump.
4. Crack the discharge valve to about 20 % open.
5. Vent the casing at the top plug until liquid runs free, then refit the plug.
6. Check motor rotation by a momentary bump start with the coupling guard fitted.
7. Start the motor and watch the discharge pressure rise within 5 seconds.
8. Open the discharge valve to the duty point within 30 seconds of start.
9. Verify discharge pressure 6.0 to 6.8 bar gauge, motor current below nameplate FLC, and vibration below 2.8 mm/s rms.
10. Record the start in the shift log with time, pressure, current and vibration.

If the pump does not build pressure within 5 seconds, stop immediately. Running a centrifugal pump at shut-off head for more than 60 seconds overheats the casing and the seal.

## 9. Normal Operating Limits

Vibration severity follows ISO 20816-3 for group 2 machines of 15 to 300 kW. Below 2.3 mm/s rms is good. 2.3 to 4.5 mm/s rms is acceptable for unrestricted long-term operation. 4.5 to 7.1 mm/s rms is an alarm condition: investigate within one shift. Above 7.1 mm/s rms the pump must be stopped. Bearing housing temperature alarm is 80 C, trip is 90 C. Motor current must stay below the nameplate full load current. Minimum continuous flow is 36 m3/h; running below it for more than 60 seconds causes internal recirculation and rapid temperature rise.

## 10. Shutdown Procedure

Normal shutdown: throttle the discharge valve to about 20 %, stop the motor, close the discharge valve, and close the suction valve only after the pump has coasted to a stop. Keep the seal flush open until rotation has stopped. For a shutdown longer than 30 days, drain the casing, remove the casing drain plug, and rotate the shaft by hand every two weeks to prevent brinelling of the bearings. For any maintenance work, apply LOTO-001 before touching the pump.

## 11. Spare Parts

| Part | Part number | Quantity per pump |
| Drive end bearing | SKF 6309 C3 | 1 |
| Non-drive end bearing | SKF 6309 C3 | 1 |
| Casing gasket | GK-CP80-200-2.0 | 1 |
| Wear ring, casing | WR-CP80-210-C | 1 |
| Wear ring, impeller | WR-CP80-210-I | 1 |
| Mechanical seal | John Crane Type 21, 45 mm | 1 |
| Shaft sleeve | SS-CP80-45 | 1 |
| Coupling element | CE-100-SP | 1 |
| Flush orifice | OR-3.0-SS | 1 |

Only original equipment parts are approved for P-101. A non-OEM seal changes the seal setting dimension and will leak.
