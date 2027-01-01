import { HeatingType, PropertyCondition, PropertySort, PropertyStatus, PropertyType } from './property.models';

/** Texts for the enum values the service sends. */
export const TYPE_LABELS: Record<PropertyType, string> = {
  Apartment: 'Apartment',
  House: 'House',
  Commercial: 'Commercial space',
  Land: 'Land',
};

export const STATUS_LABELS: Record<PropertyStatus, string> = {
  Draft: 'Draft',
  OpenForBrokers: 'Open for brokers',
  Represented: 'Represented by a broker',
  Listed: 'Auction open',
  Sold: 'Sold',
};

export const HEATING_LABELS: Record<HeatingType, string> = {
  None: 'No heating',
  District: 'District heating',
  GasBoiler: 'Gas boiler',
  Electric: 'Electric',
  StorageHeater: 'Storage heater',
  HeatPump: 'Heat pump',
  SolidFuel: 'Solid fuel',
};

export const CONDITION_LABELS: Record<PropertyCondition, string> = {
  New: 'New',
  Renovated: 'Renovated',
  Good: 'Good',
  NeedsRenovation: 'Needs renovation',
  UnderConstruction: 'Under construction',
};

export const SORT_LABELS: Record<PropertySort, string> = {
  Newest: 'Newest first',
  PriceLowToHigh: 'Price: low to high',
  PriceHighToLow: 'Price: high to low',
  LargestArea: 'Largest first',
};

const euros = new Intl.NumberFormat('sr-Latn-RS', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 });

/** `175.000 €`, or a dash when there is no price yet. */
export function formatPrice(price: number | null | undefined): string {
  return price == null ? '—' : euros.format(price);
}

/** `2.188 €/m²`, or nothing when there is no price yet. */
export function formatPricePerM2(price: number | null, areaM2: number): string {
  return price == null || !areaM2 ? '' : `${euros.format(Math.round(price / areaM2))}/m²`;
}

/** `2.5 rooms · 64 m² · floor 3/5`, leaving out what is not known. */
export function describeSpace(property: {
  areaM2: number | null;
  rooms: number | null;
  floor: number | null;
  totalFloors: number | null;
}): string {
  const parts: string[] = [];
  if (property.rooms != null) {
    parts.push(property.rooms === 1 ? '1 room' : `${property.rooms} rooms`);
  }
  if (property.areaM2 != null) {
    parts.push(`${property.areaM2} m²`);
  }
  if (property.floor != null) {
    parts.push(property.totalFloors != null ? `floor ${property.floor}/${property.totalFloors}` : `floor ${property.floor}`);
  } else if (property.totalFloors != null) {
    parts.push(`${property.totalFloors} floors`);
  }
  return parts.join(' · ');
}
