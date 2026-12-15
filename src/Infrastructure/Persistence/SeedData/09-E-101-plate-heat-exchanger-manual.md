---
title: E-101 Plate Heat Exchanger Operation and Maintenance Manual
type: EquipmentManual
equipment: E-101
line: Line-1
version: 2.1
source: EquipTech Plant Documentation Library - OEM Manual Library
format: PDF
synthetic: true
---
# E-101 Plate Heat Exchanger Operation and Maintenance Manual

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Document TP-60N-IOM, revision 2.1, effective 2026-01-01. Applies to the gasketed plate heat exchanger tagged E-101 on Line-1, serial number SN-E-101-004, which cools the Line-1 process circuit against the cooling water supply from P-101. Exchangers E-201 and E-301 are the same model and frame and use this manual.

## 1. Scope and Identification

E-101 is an OEM model TP-60-N gasketed plate heat exchanger with a painted carbon steel frame, 60 heat transfer plates and two end cover plates. The tag plate is riveted to the fixed frame cover and carries the model, the serial number, the design pressure and the plate count at build. The plate pack is held between the fixed and movable covers by four M30 tie bolts. Flow is counter-current: cooling water from P-101 enters at the fixed frame side, process fluid enters at the movable frame side.

## 2. Design Specifications

| Parameter | Value |
| Model | TP-60-N, gasketed, single pass |
| Plate count | 60 heat transfer plates plus 2 end plates |
| Effective surface area | 42 m2 |
| Plate material | 316L stainless steel, 0.5 mm |
| Gasket material | NBR, clipped |
| Design pressure, both sides | 10 bar gauge |
| Design temperature | 95 C |
| Test pressure | 13 bar gauge |
| Cooling water side flow | 120 m3/h at 32 C in, 38 C out |
| Process side flow | 65 m3/h at 45 C in, 34 C out |
| Duty | 830 kW |
| Pressure drop, clean, water side | 0.38 bar |
| Pressure drop, clean, process side | 0.45 bar |
| Connection size | DN 100, PN 16, all four ports |
| Plate pack tightening dimension | 638 mm plus 2, minus 0 |
| Maximum permitted plate pack dimension | 655 mm |

The water side of E-101 is protected by the P-101 discharge pressure, which is 6.4 bar gauge at the duty point. Both sides of the exchanger are rated for 10 bar gauge, so a single side can be isolated and drained without exceeding the rating of the other. Never pressurise one side above 10 bar to test the other.

## 3. Plate and Gasket Construction

Each plate carries a chevron corrugation at a 60 degree angle, which sets the gap between plates and generates the turbulence that gives the exchanger its high heat transfer coefficient. The corrugation pattern also sets the plate-to-plate contact points that support the pack against differential pressure. A plate that has been straightened, re-corrugated or welded is no longer a supported part and must be replaced.

The gasket is clipped into the gasket groove around the plate edge and around the port holes. The groove is not a compression seal in the way a flange gasket is: the seal is made by the plate pack dimension, not by bolt torque. Gaskets are supplied as a matched set for the plate count and must not be mixed between plate patterns. A gasket that sits proud of its groove, or one that has been stretched, will leak at the first thermal cycle.

The plate pattern alternates so that the four ports form two independent circuits. In the standard build, ports H1 and H2 carry the cooling water and ports H3 and H4 carry the process fluid. The blind port gasket position decides the circuit, so a plate refitted the wrong way round changes the flow path and the exchanger will not reach duty.

## 4. Tightening and Plate Pack Dimension

The plate pack is set by dimension, not by torque. Measure the plate pack across the two covers with a tape or a setting bar at each of the four corners, before and after tightening. The correct dimension at 20 C with new gaskets is 638 mm. Used gaskets that have taken a set may require a pack dimension 3 to 5 mm shorter to seal, and this is acceptable up to the 655 mm limit only if the pack was previously compressed further.

| Fastener | Size and grade | Torque |
| Tie bolts, four off | M30, 8.8 | 300 Nm |
| Tie bolt nuts, lubricated | M30 | 300 Nm |
| Frame foot anchor bolts | M20, 8.8 | 400 Nm |
| Port flange bolts DN 100 | M16, 8.8 | 120 Nm |
| Lifting lug bolts | M16, 8.8 | 120 Nm |

Tighten the four tie bolts in diagonal pairs, in three passes at 100 Nm, 220 Nm and 300 Nm, checking the pack dimension at each corner after every pass. The four corner dimensions must agree within 1 mm. Do not exceed 300 Nm to stop a leak: a leak at the gasket is a gasket or dimension problem, and additional torque crushes the gasket into the groove and deforms the plates. A pack tightened beyond 655 mm has permanently reduced the plate gap and the exchanger will not recover its duty.

## 5. Process Connections and Valves

The cooling water inlet and outlet are fitted with isolation valves for maintenance. The process side is isolated by its own block valves and drained before any work on the pack. Where the process fluid is hazardous, the process side is positively isolated with a spectacle blind or a spade, not by a valve alone.

| Connection | Service | Isolation |
| Water inlet | From P-101 discharge | Butterfly valve, lockable |
| Water outlet | Return to CT-101 | Butterfly valve, lockable |
| Process inlet | From Line-1 process circuit | Ball valve plus spectacle blind |
| Process outlet | To Line-1 process circuit | Ball valve plus spectacle blind |
| Vent, top of each side | Air release at fill | Plug, 1/2 inch |
| Drain, bottom of each side | Drain before opening | Plug, 1/2 inch |

Vent both sides at the top plugs when filling and close them only when liquid runs free. A plate exchanger that is started with air trapped in the top of the pack will run with a dry patch, and the gaskets in that patch will harden and fail.

## 6. Operating Limits and Fouling Control

The exchanger is limited by the cooling water quality, not by the process. Cooling water suspended solids above 500 mg/l will settle in the low-velocity zones between the port and the corrugation, and the first sign is a rising pressure drop rather than a falling outlet temperature. Record the pressure drop across each side weekly and treat a rise above 0.60 bar on the water side as a fouling alarm.

| Measurement | Normal | Alarm | Action |
| Water side pressure drop | 0.38 bar | 0.60 bar | Clean the water side within 30 days |
| Process side pressure drop | 0.45 bar | 0.70 bar | Clean the process side within 30 days |
| Process outlet temperature | 34 C | 37 C | Check flow, fouling and cooling water temperature |
| Water outlet temperature | 38 C | 41 C | Check CT-101 performance and water flow |
| Approach temperature | 4 C | 6 C | Investigate scaling on the water side |

Do not operate E-101 with one side isolated and the other at full pressure and temperature for more than 8 hours. The differential temperature across an isolated pack bows the plates and the gasket set takes a permanent set on the cold side.

## 7. Leakage and Cross-Contamination

An external leak appears as a drip from the plate edge or from the port area and is visible without dismantling. An internal leak passes water into the process circuit and is detected by a process side level rise, a change in process conductivity or a loss of cooling water make-up balance. The gasket arrangement in a gasketed exchanger gives a tell-tale path to atmosphere for most internal leaks, so an internal leak that shows no external trace means two adjacent gaskets have failed together.

| Symptom | Likely cause | Check |
| Drip at plate edge, cold | Gasket set, pack dimension too long | Measure pack dimension, re-tighten to 638 mm |
| Drip that stops when hot | Gasket hardened, lost elasticity | Replace the gasket set |
| Drip at port area | Gasket displaced in the port groove | Dismantle the affected plate, refit the gasket |
| Water in the process circuit | Two adjacent gaskets failed, or a cracked plate | Pressure test each side separately, inspect plates |
| Leak after maintenance | Plate fitted reversed, wrong gasket pattern | Compare the plate pattern with the assembly drawing |

Never weld, braze or use a sealing compound on a leaking plate. A plate that has been repaired by welding will crack at the weld toe within weeks and the crack will pass fluid between the circuits.

## 8. Cleaning and Plate Handling

Clean in place first: circulate 3 percent inhibited sulphamic acid at 40 C through the water side for 60 minutes, rinse to neutral, then circulate a 1 percent caustic solution if the fouling is organic, and rinse again. Do not circulate hydrochloric acid or any chloride-bearing cleaner on 316L plates. Chloride stress corrosion cracking starts at a few hundred ppm of chloride at the plate temperature and cannot be stopped once it begins.

If cleaning in place does not restore the pressure drop, dismantle the pack. Mark every plate on the outside edge before removal so the order and the direction can be restored. Lift plates with two people or with the plate lifting device, never by the port holes. Clean each plate with a soft nylon brush and a low-pressure water jet, never with a wire brush or a metal scraper. Inspect each plate against a light for pinholes, cracks at the port lip and deformation of the corrugation.

Replace the gaskets as a complete set whenever the pack is opened. Refitting used gaskets with new ones in the same pack gives an uneven pack and a leak at the first thermal cycle. After reassembly, tighten to the 638 mm dimension, pressure test both sides separately at 13 bar, and record the pack dimension and the gasket batch number on the work order.

## 9. Spare Parts

| Part | Part number | Quantity per exchanger |
| Heat transfer plate | PL-TP60-316L | 2 |
| End plate | PL-TP60-END | 1 |
| Gasket set, full pack | GS-TP60-NBR-60 | 1 set per 60 plates |
| Gasket, single plate | GS-TP60-NBR-1 | 10 |
| Tie bolt with nut | TB-M30-8.8 | 4 |
| Port flange gasket, DN 100 | GK-DN100-PN16 | 4 |
| Frame cover seal | FS-TP60 | 2 |

Hold two spare plates and one full gasket set on site. Gaskets are date coded and NBR gaskets more than 5 years old must not be fitted. Only OEM plates and gaskets are approved for E-101: a plate with a different corrugation angle changes the pressure drop and the duty point, and a mixed pack will not seal.
