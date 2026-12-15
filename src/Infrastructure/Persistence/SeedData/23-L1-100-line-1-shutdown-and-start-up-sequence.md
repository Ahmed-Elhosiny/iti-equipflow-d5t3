---
title: Line-1 Shutdown and Start-Up Sequence
type: SOP
equipment:
line: Line-1
version: 2.2
source: EquipTech Plant Documentation Library - Operating Procedures
format: PDF
synthetic: true
---
# Line-1 Shutdown and Start-Up Sequence

*Synthetic sample document for a demo project, modelled on real procedures. Not an approved plant procedure and not for use on live equipment.*

Procedure SOP-L1-100, revision 2.2. Defines the coordinated shutdown and start-up of Line-1 as a system, covering the conveyor CV-101, the drive motor M-101, the cooling water circuit with P-101, E-101, FV-101 and CT-101, the compressed air supply C-101, and the steam supply from B-101. Owner: Line-1 production supervisor, with the maintenance supervisor for the maintenance shutdown. Review cycle: 12 months.

## 1. Purpose and Scope

Individual machine procedures already exist: SOP-C-101-01 for the compressor, SOP-B-101-01 for the boiler, and the equipment manuals for the pump and the exchanger. This procedure is the sequence that ties them together, because the order in which the machines are stopped and started decides whether the line comes back cleanly or trips on the way up.

The procedure applies to the end of shift stop, the planned weekend stop, the maintenance shutdown and the start after each. It does not cover the emergency stop, which is described in section 9, or the isolation work, which is governed by LOTO-001.

## 2. Shutdown Types and Notification

| Type | Duration | Notice | Permits |
| Normal stop | Under 4 hours | Shift handover | None |
| Weekend stop | 48 to 60 hours | 24 hours to maintenance | None unless work is planned |
| Maintenance shutdown | 8 to 72 hours | 5 working days, planning meeting | LOTO-001 for every isolation, plus the task permits |
| Extended shutdown | Over 72 hours | 10 working days | LOTO-001 plus layup instructions |
| Emergency stop | Immediate | Immediate | LOTO-001 before any entry |

Notification goes to the maintenance supervisor, the utilities operator and the shift electrician. The utilities operator must know before the cooling water and the compressed air are stopped, because the boiler and the compressor serve more than Line-1: B-101 also supplies the Line-2 wash-down set, and C-101 supplies the whole plant instrument air header.

## 3. Pre-Shutdown Preparation

1. Confirm the production plan allows the stop and the last batch has cleared the packing station.
2. Confirm the steam demand from B-101 is not needed by Line-2 during the stop window. If it is, the boiler stays running and only the Line-1 steam isolation valve is closed.
3. Confirm the compressed air demand from other users before stopping C-101. If any other line is running, C-101 stays running and only the Line-1 branch is isolated.
4. Check that the cooling water circuit has no work planned that needs the water drained, and if it does, plan the drain at the point in the sequence in section 4.
5. Confirm the maintenance work orders that need the line stopped have their permits ready, and that the isolation points are on the LOTO-001 list.
6. Record the running hours of P-101, M-101, C-101, CT-101 and BFP-101 at the start of the stop, for the PM schedule.

## 4. Process Shutdown Sequence

| Step | Action | Time | Check |
| 1 | Stop the packing station and clear the accumulation table | 0 min | Table clear |
| 2 | Stop the Line-1 infeed and run CV-101 empty | 0 to 8 min | Belt empty over the full 24 m |
| 3 | Stop CV-101 and stop M-101 | 8 min | Belt stationary, motor stopped |
| 4 | Close the Line-1 steam isolation valve, leave the header drain cracked | 10 min | Steam pressure falling at the tunnel |
| 5 | Put FIC-101 in manual and close FV-101 | 12 min | Valve closed, flow at FT-101 falling |
| 6 | Stop P-101 at the normal stop, close V-102, then V-101 | 15 min | Pump stopped, discharge pressure at zero |
| 7 | Keep the seal flush open until rotation stops, then close it | 16 min | No rotation, flush closed |
| 8 | Run the CT-101 fan at 30 Hz for 10 minutes after the pump stops | 16 to 26 min | Fan running, water cooling down |
| 9 | Stop the CT-101 fan, close the basin make-up valve if the basin is to be drained | 26 min | Fan stopped, VFD-101 at zero |
| 10 | Stop C-101 only if no other line needs air, following SOP-C-101-01 | 30 min | Compressor unloaded and stopped |
| 11 | Apply LOTO-001 to every machine that will be worked on | After step 10 | Locks and tags applied and recorded |

The cooling water is stopped before the process because the process has nothing left to cool once the tunnel and the packing line are down. The fan runs on for 10 minutes after P-101 stops so that the water sitting in E-101 is not left hot, which sets the gaskets and leaves a fouling layer on the plates.

Never stop P-101 before closing the discharge valve V-102. A pump stopped against an open discharge can be turned backwards by the static head through the line, and the seal runs dry in the reverse direction.

## 5. Utility Shutdown Sequence

The utilities are stopped in this order, and only after the process is down: steam, then cooling water, then compressed air. Instrument air is always the last utility to be removed, because every control valve on the line depends on it to reach its fail position in a controlled way.

| Utility | Isolation point | Effect on Line-1 |
| Steam | Line-1 steam isolation valve at the tunnel | Shrink tunnel cools, no process heat |
| Cooling water | V-102 and V-101 closed, P-101 stopped, CT-101 fan stopped | No cooling, process side warms to ambient |
| Compressed air, Line-1 branch | Line-1 branch isolation valve at the header | Actuators fail to position, no pneumatic tools |
| Compressed air, plant | C-101 stopped, receiver isolated | All pneumatic valves on all lines fail |
| Electrical, Line-1 MCC | Individual breakers under LOTO-001 | Machine by machine, never the whole board unless planned |

The plant air and the plant steam are shared with the other lines. The Line-1 shutdown must not remove a utility another line is using. The utilities operator confirms with each line before the plant air or the plant steam is stopped.

## 6. Isolation and LOTO Application

Isolation follows LOTO-001 and the six-step sequence. For a Line-1 maintenance shutdown the isolation points are applied in this order: process valves, then electrical breakers, then instrument air, then the drains and vents.

| Equipment | Isolation points |
| P-101 | MCC breaker 3B-12, suction V-101, discharge V-102, seal flush line closed and bled |
| M-101 | MCC breaker 3B-14, coupling guard removed only after the lock is applied |
| C-101 | MCC breaker 4A-07, receiver isolation valve, receiver vented |
| CV-101 | MCC breaker 2C-05, gravity take-up raised and pinned, belt blocked |
| CT-101 fan | MCC breaker 3B-21, fan proved stationary, VFD DC bus proved below 50 V |
| E-101 | Water side valves closed and drained, process side blocked and blinded where the process fluid is hazardous |
| FV-101 | Loop in manual, air isolated, valve proved in the fail position |

Each isolation is recorded on the work permit with the reading that proves it: the voltage test, the pressure gauge, the physical block. A lock without a verification is not an isolation, it is a lock.

## 7. Start-Up Prerequisites

1. All work permits for the shutdown are closed and all locks removed by the people who applied them.
2. All guards are refitted, all tools are removed, and every worker is clear of the machines.
3. The maintenance supervisor signs the line back to production on the handover sheet, listing any punch list items still open.
4. The cooling water circuit is filled, vented and proved full at E-101 and at the P-101 casing.
5. The instrument air header is at 6.5 bar and the receiver is above 6.8 bar.
6. The steam header is dry and the tunnel drain is open.
7. The CMMS shows the PM tasks completed for the shutdown, or a written deferral from the plant engineer.

## 8. Start-Up Sequence

| Step | Action | Check |
| 1 | Start C-101 per SOP-C-101-01 and confirm the instrument air header at 6.5 bar | Header stable, dryer dew point at 3 C |
| 2 | Start B-101 if steam is needed, warm the header, confirm 10 bar | Steam dry, tunnel drain closed |
| 3 | Start the CT-101 fan at 30 Hz and confirm rotation and current | 33 to 35 A at 50 Hz, no vibration |
| 4 | Open V-101 fully, open the seal flush, vent the P-101 casing | Liquid free at the vent plug |
| 5 | Start P-101 and confirm discharge pressure within 5 seconds | 6.0 to 6.8 bar gauge |
| 6 | Open V-102 to the duty point and put FIC-101 in automatic | 120 m3/h at FT-101 |
| 7 | Bring the CT-101 fan to the speed the control system asks for | Cold water at 32 C within 30 minutes |
| 8 | Confirm E-101 outlet temperature and both pressure drops | 34 C process out, 0.38 bar water side |
| 9 | Start M-101 and CV-101 empty, check tracking over 2 revolutions | Belt centred, no slip at start |
| 10 | Start the infeed, confirm the line runs at rate, record the readings | Line at rate, no alarms |

The fan is started before the pump so that the first water to arrive at E-101 is already being cooled. Starting the pump first sends 38 C water into the exchanger and the process side sees a temperature step that trips the tunnel temperature interlock about one time in three.

## 9. Interlocks and Permissives

| Interlock | Condition | Effect |
| IL-101 | CT-101 fan not proven running, drive faulted or output below 5 Hz | P-101 start permissive blocked |
| IL-102 | P-101 seal flush flow not proven at the sight glass | P-101 start permissive blocked |
| IL-103 | Instrument air header below 5.0 bar | Line-1 stop, all actuators to fail position |
| IL-104 | E-101 process outlet above 45 C | Line-1 stop, tunnel heat off |
| IL-105 | B-101 steam pressure above 10.8 bar | Burner trip, not a Line-1 trip |
| IL-106 | C-101 discharge temperature above 110 C | Compressor trip, plant air lost |
| IL-107 | CT-101 basin level below the low mark | Fan trip, P-101 trip |

No interlock is bypassed to start the line. If an interlock prevents a start, the cause is found. A bypassed interlock is recorded as an incident and reported to the plant engineer the same shift, because the next person to press start will believe the line is protected when it is not.

## 10. Post Start-Up Checks and Records

| Check | Time after start | Acceptance |
| P-101 discharge pressure | 1 minute | 6.0 to 6.8 bar gauge |
| P-101 motor current | 1 minute | below 81 A |
| P-101 vibration | 15 minutes | below 2.8 mm/s rms |
| Bearing housing temperature | 30 minutes | below 75 C, stable |
| E-101 process outlet temperature | 30 minutes | 34 C plus or minus 2 C |
| CT-101 cold water temperature | 60 minutes | 32 C plus or minus 1 C |
| Instrument air header | 15 minutes | 6.5 bar, no leak |
| CV-101 belt tracking | 2 revolutions | Centred, no edge contact |
| Steam pressure at the tunnel | 30 minutes | 8 to 10 bar |

Record the start time, the readings and any abnormal observation on the shift log and in the CMMS against each asset. Any reading outside the acceptance band is raised with the maintenance supervisor before the end of the shift, and any trip during the first 4 hours is treated as a commissioning fault, not as bad luck: the shutdown work is inspected before the line is run again.
