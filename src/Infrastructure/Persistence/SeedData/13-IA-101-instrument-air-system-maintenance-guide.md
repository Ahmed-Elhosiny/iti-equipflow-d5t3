---
title: Line-1 Instrument Air System Maintenance Guide
type: MaintenanceGuide
equipment: C-101
line: Line-1
version: 1.1
source: EquipTech Plant Documentation Library - Maintenance Engineering
format: PDF
synthetic: true
---
# Line-1 Instrument Air System Maintenance Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide MG-IA-1.1, revision 1.1. Covers the Line-1 instrument air system from the compressor C-101 through the refrigerated dryer AD-101, the coalescing filters, the receiver AR-101 and the instrument header that supplies every pneumatic control valve on Line-1, including FV-101. Plant air for tools and for the packing line actuators is taken from the same receiver.

## 1. System Description

C-101 delivers oil-flooded compressed air at 7.5 bar gauge into an aftercooler and a bulk water separator. The air then passes through the pre-filter IAF-101A, the refrigerated dryer AD-101, the coalescing filter IAF-101B and a dust filter, and enters the receiver AR-101. From the receiver the air leaves on two branches: the plant air branch at 7.0 bar for tools and actuators, and the instrument air branch at 6.5 bar for the control valves, positioners and analysers.

The instrument branch is the one that matters for production. A loss of instrument air does not stop the plant immediately: it drives every spring return valve to its fail position. FV-101 fails open, the level control valve on the Line-1 sump fails closed, and the packing line diverter valves fail to the reject position. The plant runs for about 4 minutes on the receiver before the pressure falls below the 5.0 bar trip.

## 2. Design Data

| Parameter | Value |
| Compressor free air delivery | 7.2 m3/min at 7.5 bar gauge |
| Compressor motor | 45 kW, 82 A full load |
| Aftercooler outlet temperature | within 10 C of ambient |
| Dryer type | Refrigerated, non-cycling |
| Dryer rated flow | 7.5 m3/min at 7 bar |
| Dryer pressure dew point | 3 C |
| Dryer refrigerant | R134a, 0.9 kg charge |
| Pre-filter | Coalescing, 1 micron, 0.5 mg/m3 oil carry over |
| After-filter | Coalescing, 0.01 micron, 0.01 mg/m3 |
| Dust filter | 1 micron particulate |
| Receiver volume | 2.0 m3, vertical, PN 11 |
| Receiver safety valve | Set at 8.5 bar gauge |
| Instrument header pressure | 6.5 bar gauge |
| Instrument header low alarm | 5.5 bar |
| Instrument header trip | 5.0 bar |
| Air quality target | ISO 8573-1 class 1.4.1 |
| Total instrument air demand | 4.8 m3/min at peak |

The compressor is sized for the plant air and instrument air together, with about 30 percent margin at peak demand. Do not add a permanent instrument air consumer without recalculating the margin: the 4 minute ride-through on the receiver is the only buffer between a compressor trip and a line stop.

## 3. Compressor Air Intake and Cooling

The intake filter is a 2000 hour item and the restriction indicator must be in the green zone. A restricted intake raises the discharge temperature, lowers the delivered flow and pulls oil past the separator. The intake is taken from inside the compressor room at 3 m above floor level, which keeps it clear of dust but also means the room temperature sets the intake temperature. Keep the room louvres clear and the room below 45 C.

The oil cooler and the aftercooler are air cooled and are cleaned from the outside with low pressure air or a soft brush at every 2000 hour service. Fin blockage is visible as a rise in discharge temperature at constant load, and it is the first thing to check before suspecting the thermostatic valve. Discharge temperature limits are in SOP-C-101-01: normal 75 to 95 C, alarm 105 C, trip 110 C.

## 4. Refrigerated Dryer AD-101

The dryer cools the air to about 5 C so that water condenses out before the air reaches the instrument header. The refrigerant circuit is sealed and must only be worked on by a certified refrigeration technician.

| Check | Interval | Acceptance |
| Inlet air temperature | Weekly | below 45 C |
| Condensate drain operation | Weekly | Drains on each cycle, no continuous air loss |
| Evaporator outlet dew point | Monthly | 3 C plus or minus 2 C at 7 bar |
| Refrigerant sight glass | Monthly | Clear, no bubbles at steady load |
| Condenser coil | Quarterly | Clean, no lint or dust mat |
| Compressor running hours | Monthly | Record against the service interval |

A drain trap that fails open wastes air continuously and the compressor runs loaded all shift. A drain trap that fails closed passes water downstream, the after-filter loads up, and water reaches the positioners. Check the trap by watching the drain cycle with the dryer running: a healthy trap discharges in a short burst every 2 to 4 minutes, and it does not hiss between bursts.

The dew point is the one number that proves the dryer is working. Measure it with a portable dew point meter at the dryer outlet sample point at 7 bar and record it. A dew point above 10 C means the dryer is not cooling: check the condenser, the refrigerant charge and the evaporator, in that order.

## 5. Filters, Receiver and Header

| Item | Interval | Task |
| Pre-filter IAF-101A | 2000 h or 1.0 bar differential | Replace the element |
| After-filter IAF-101B | 4000 h or 0.7 bar differential | Replace the element |
| Dust filter | 8000 h | Replace the element |
| Receiver AR-101 | Annually | Drain, inspect internally, check the safety valve, check the drain valve |
| Receiver drain | Every shift | Drain condensate until only air escapes |
| Header low point drains | Weekly | Drain, confirm no water |
| Header pressure gauge | Annually | Calibrate against a certified gauge |

The receiver is a pressure vessel and its internal inspection is part of the statutory programme. Never enter the receiver: it is a confined space under CSE-001 and the internal inspection is done by the inspection contractor through the manway with the vessel isolated, depressurised, drained and blinded.

Do not fit a bypass around the dryer. A bypass is the fastest way to fill the instrument header with water and lose every control valve on the line at the same moment.

## 6. Dew Point, Purity and Leak Testing

Instrument air quality is checked quarterly against ISO 8573-1 class 1.4.1: 0.1 micron particle filtration, a pressure dew point of 3 C, and 0.01 mg/m3 oil. Take the sample from the header sample point with a calibrated dew point meter and an oil indicator tube, and record both readings with the ambient temperature.

Leak testing is done by isolation: close the receiver outlet, record the pressure, wait 30 minutes and record again. A drop of more than 0.3 bar in 30 minutes on the instrument branch is a leak that must be found. The usual leak points on Line-1 are the positioner filter regulator bowls, the actuator diaphragm cases, the tube fittings at the marshalling cabinet and the cylinder valve on the packing diverter. A single leaking diaphragm can consume 0.3 m3/min and keep the compressor loaded overnight.

## 7. Common Faults

| Fault | Cause | Check | Fix |
| Instrument header pressure low | Compressor unloaded on high temperature, dryer blocked, major leak | Compressor load state, filter differential, 30 minute leak test | Clear the cause, replace the filter, repair the leak |
| Water in the header | Dryer not cooling, drain trap failed closed, filter saturated | Dew point at the dryer outlet, trap cycle, filter differential | Repair the dryer, replace the trap, replace the elements |
| Oil in the header | Separator element failed, after-filter saturated | Oil carry over at the pre-filter bowl, separator differential above 1.4 bar | Replace the separator element and the after-filter |
| Compressor cycling rapidly | Receiver drain stuck open, demand above capacity | Drain condition, air demand against 7.2 m3/min | Repair the drain, sequence a second compressor |
| Positioners sticky | Water or oil at the regulator bowl | Regulator bowl, filter element condition | Clean and dry, replace the element |
| High dew point at the header | Dryer bypassed, dryer fault | Bypass valve position, dew point at the dryer outlet | Close the bypass, repair the dryer |

## 8. Maintenance Schedule

| Interval | Task | Owner |
| Daily | Drain the receiver, check the header pressure and the compressor running hours | Operator |
| Weekly | Check the dryer drain cycle, the intake restriction indicator, the room temperature, the header low point drains | Operator |
| Monthly | Measure the dryer dew point, check the filter differentials, check the receiver safety valve for leaks | Technician |
| 2000 hours | Compressor intake filter, oil filter, clean the coolers, pre-filter element | Technician |
| 4000 hours | Compressor oil and separator element, after-filter element | Technician |
| 8000 hours | Dust filter, header calibration check, full leak survey | Technician |
| Annually | Receiver internal inspection, safety valve certification, dryer refrigerant check | Contractor |

Every task closes with the readings recorded on the work order: header pressure, dew point, filter differential and oil carry over. A task closed without a reading is not closed.
