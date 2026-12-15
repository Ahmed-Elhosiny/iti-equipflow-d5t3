---
title: SPR-100 Spare Parts and Stores Guide
type: MaintenanceGuide
equipment:
line:
version: 1.4
source: EquipTech Plant Documentation Library - Maintenance Planning
format: PDF
synthetic: true
---
# SPR-100 Spare Parts and Stores Guide

*Synthetic sample document for a demo project, modelled on real equipment. Not OEM documentation and not for use on live equipment.*

Guide SPR-100, revision 1.4. Sets the spare parts policy for the EquipTech plant: criticality, stock levels, storage conditions, shelf life and ordering. It applies to every part held in the maintenance store and to every part ordered against a work order. Owner: Maintenance Planning.

## 1. Purpose and Scope

A spare part is only worth holding if the machine it fits would otherwise stop the plant. This guide sets how that judgement is made, how much of each part is held, and how the part is stored so that it works when it is taken off the shelf. It covers mechanical, electrical and instrument spares, consumables and lubricants. It does not cover production raw materials or packaging, which are held by the logistics function.

## 2. Stock Categories and Criticality

| Category | Definition | Stock policy |
| A, critical | Failure stops a line, or creates a safety or environmental risk, and the lead time is longer than the repair window | Hold at least one, on site, at all times |
| B, important | Failure degrades production or stops a single machine with a workaround available | Hold one, or a shared pool across the three lines |
| C, consumable | Used routinely, short lead time, low unit cost | Hold to a minimum and maximum level, reorder at the minimum |
| D, non stock | Ordered against the work order, no stock held | No stock, order on demand |

Criticality is assigned when the part is created in the CMMS and reviewed annually. A part that is A for one line is A for the plant: the three lines use the same OEM pump model, the same motor frame for the conveyor drive and the same cooling tower design, so one critical spare covers three machines.

## 3. Critical Spares List

| Part | Fits | Stock | Lead time |
| Mechanical seal, John Crane Type 21, 45 mm | P-101, P-201, P-301 | 2 | 6 weeks |
| Bearing, SKF 6309 C3 | P-101 both positions, M-101 non-drive end | 4 | 1 week |
| Bearing, SKF 6311 C3 | M-101 drive end | 2 | 1 week |
| Casing gasket GK-CP80-200-2.0 | P-101, P-201, P-301 | 4 | 2 weeks |
| Wear ring set, casing and impeller | P-101 family | 2 sets | 4 weeks |
| Shaft sleeve SS-CP80-45 | P-101 family | 2 | 4 weeks |
| Coupling element CE-100-SP | P-101, M-101, CV-101 | 3 | 2 weeks |
| Flush orifice OR-3.0-SS | P-101 family | 6 | 1 week |
| Gasket set GS-TP60-NBR-60, full pack | E-101, E-201, E-301 | 1 set | 4 weeks |
| Heat transfer plate PL-TP60-316L | E-101 | 2 | 4 weeks |
| Positioner PS-EP5-24 | FV-101, FV-201, FV-301 | 1 | 3 weeks |
| VFD, 22 kW, VFD-22-400-IP21 | VFD-101 | 1 | 8 weeks |
| Compressor oil separator element | C-101 family | 2 | 3 weeks |
| Boiler flame detector | B-101 | 1 | 3 weeks |
| Fan gearbox oil seal kit | CT-101 | 1 | 4 weeks |

The list above is the plant minimum. Any part on it that is not on the shelf is an escalation to the maintenance manager the same day, not a note for the next order.

## 4. Minimum and Maximum Stock Levels

Each stocked part carries a minimum, a maximum and a reorder point in the CMMS. The reorder point is set from the lead time and the consumption rate: a part with a 6 week lead time and one unit consumed every 9 months needs a reorder point of one, not of zero.

| Part | Minimum | Maximum | Reorder at |
| Mechanical seal, Type 21 | 2 | 4 | 2 |
| Bearing 6309 C3 | 4 | 8 | 4 |
| Casing gasket | 4 | 8 | 4 |
| Coupling element | 3 | 6 | 3 |
| Flush orifice | 6 | 12 | 6 |
| Gasket set, E-101 full pack | 1 | 2 | 1 |
| VFD 22 kW | 1 | 1 | 1 |
| Compressor separator element | 2 | 3 | 2 |

Stores issues are recorded against the work order, not against a department. A part issued without a work order number is recorded as a general issue and reviewed monthly: an unexplained general issue is usually a part taken for a job that was never closed.

## 5. Storage Conditions and Shelf Life

| Item | Storage condition | Shelf life |
| Bearings, sealed | Flat, original packaging, dry, 5 to 40 C | 5 years, or per the date code |
| Mechanical seal | Original box, faces protected, dry, no direct sun | 3 years for the elastomer |
| Gaskets, NBR | Flat, away from light and ozone, 5 to 30 C | 5 years |
| Gaskets, spiral wound | Flat, in the original wrap, no compression | 5 years |
| Grease, sealed drum | Dry, 5 to 40 C, lid closed | 3 years sealed, 12 months after opening |
| Gear oil, sealed drum | Dry, 5 to 40 C | 4 years sealed |
| Compressor lubricant | Dry, frost free | Per the OEM date code, typically 2 years |
| VFD and electronic cards | Original antistatic packaging, dry, below 40 C | No shelf life limit, but power up annually |
| Refrigerant | Upright, below 40 C | No limit, cylinder test date applies |
| Calibration gas | Upright, below 40 C | 12 months from filling |
| Elastomer hoses and belts | Away from light, ozone and heat, hung not folded | 5 years |

Never store a bearing on its side in a way that loads the race, never store a gasket on edge, and never store a VFD in an area where the temperature swings: condensation inside a stored drive is the reason a spare that has sat for 2 years fails on its first start. Power up a stored VFD for 30 minutes every 12 months to reform the DC bus capacitors.

## 6. Issue, Return and Warranty

Parts are issued against a work order and signed for by the technician. A part that is taken and not used is returned to stores the same shift with the packaging and the label, and the work order is credited. A part that has been fitted and removed is not returned to stock: it is either scrapped or sent for repair, and the decision is recorded on the work order.

| Situation | Action |
| Part fitted and works | Close the work order, record the part number and serial |
| Part fitted and failed within warranty | Raise a warranty claim, keep the part, keep the packaging, photograph the failure |
| Part not used, packaging intact | Return to stock the same shift |
| Part used, removed from service | Tag as failed, keep for inspection if the failure is under investigation |
| Part damaged in stores | Scrap and record, order a replacement |

Failed parts from a fault investigation are kept for 30 days after the report is issued. A bearing that failed from a known cause is scrapped. A bearing that failed for an unknown reason is cut open and photographed before it is scrapped, because the race surface is the only evidence of what happened.

## 7. Identification and Part Numbering

Every part carries the OEM part number in the CMMS description, plus the plant stock code. Where an OEM part has a superseded number, both numbers are recorded so that a search finds the item either way. Where a part is a plant standard item, such as a flange gasket, the plant standard number is used.

| Prefix | Category |
| SP | Spare part, mechanical |
| EL | Electrical |
| IN | Instrument |
| GK | Gasket |
| LB | Lubricant |
| CN | Consumable |
| TL | Tooling |

Never create a duplicate stock code for a part that is already stocked under another number. Search by the OEM number first, then by description, then by the machine it fits. Duplicate codes split the stock level and the part is then out of stock in two places at once.

## 8. Stock Take and Obsolescence

A full stock take is carried out annually and a cycle count of category A parts quarterly. The stock take counts the physical quantity, checks the condition, and checks the shelf life date against the review date. A part past its shelf life is scrapped and replaced, not kept on the shelf hoping.

| Review | Frequency | Owner |
| Cycle count, category A | Quarterly | Stores |
| Cycle count, category B and C | Annually | Stores |
| Shelf life review | Annually, and on every issue | Stores |
| Obsolescence review | Annually | Maintenance Planning |
| Critical spares review | Annually | Plant engineer |

A part that has not moved in 3 years is reviewed for obsolescence. A part that fits a machine that has been removed from the plant is scrapped. A part that is obsolete but still fits a machine in service is retained and flagged, because the OEM may not supply it again.

## 9. Ordering and Lead Times

Orders are raised against the reorder point, not against a feeling. The purchase request carries the part number, the quantity, the machine it fits, the work order it supports and the required date. A part needed for a breakdown is raised as urgent and the maintenance manager approves it.

| Lead time band | Parts | Action |
| Under 2 weeks | Bearings, gaskets, orifices, consumables | Standard order at the reorder point |
| 2 to 4 weeks | Seal kits, plates, positioners, elements | Order at the reorder point, confirm the delivery date weekly |
| 4 to 8 weeks | Mechanical seals, VFD, wear rings | Hold the minimum at all times, order the replacement as soon as one is consumed |
| Over 8 weeks | Any OEM special | Hold one, review the stock position at every monthly planning meeting |

Long lead time parts are the ones that stop the plant for a month. For those, the stock rule is one on the shelf and one on order the moment the shelf item is used, so that the plant is never more than one failure away from a month of downtime.
