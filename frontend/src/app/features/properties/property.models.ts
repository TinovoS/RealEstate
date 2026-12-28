/** The JSON of the Property service, with the same names as its C# DTOs (camelCase). Enums are text. */

export const PROPERTY_TYPES = ['Apartment', 'House', 'Commercial', 'Land'] as const;
export type PropertyType = (typeof PROPERTY_TYPES)[number];

export const PROPERTY_STATUSES = ['Draft', 'OpenForBrokers', 'Represented', 'Listed', 'Sold'] as const;
export type PropertyStatus = (typeof PROPERTY_STATUSES)[number];

export const HEATING_TYPES = [
  'None',
  'District',
  'GasBoiler',
  'Electric',
  'StorageHeater',
  'HeatPump',
  'SolidFuel',
] as const;
export type HeatingType = (typeof HEATING_TYPES)[number];

export const PROPERTY_CONDITIONS = ['New', 'Renovated', 'Good', 'NeedsRenovation', 'UnderConstruction'] as const;
export type PropertyCondition = (typeof PROPERTY_CONDITIONS)[number];

export const PROPERTY_SORTS = ['Newest', 'PriceLowToHigh', 'PriceHighToLow', 'LargestArea'] as const;
export type PropertySort = (typeof PROPERTY_SORTS)[number];

/** One image (`PropertyImageResponse`). `url` is relative to the API base. */
export interface PropertyImage {
  id: string;
  url: string;
  sortOrder: number;
  isCover: boolean;
  contentType: string;
  sizeBytes: number;
}

/** What the seller fills in: the body of `POST /properties` and `PUT /properties/{id}` (`PropertyDetailsRequest`). */
export interface PropertyDetails {
  title: string;
  description: string;
  type: PropertyType;
  city: string;
  municipality: string;
  address: string;
  areaM2: number | null;
  rooms: number | null;
  floor: number | null;
  totalFloors: number | null;
  yearBuilt: number | null;
  heating: HeatingType | null;
  condition: PropertyCondition | null;
  isFurnished: boolean;
  hasElevator: boolean;
  hasTerrace: boolean;
  hasParking: boolean;
  isRegistered: boolean;
  expectedPrice: number | null;
}

/** A property as its seller sees it, with the private fields (`SellerPropertyResponse`). */
export interface SellerProperty extends PropertyDetails {
  id: string;
  status: PropertyStatus;
  agreedPrice: number | null;
  representingBrokerId: string | null;
  /** The badge "Cadastre checked": the broker checked the cadastre and the ownership is clear. */
  cadastreVerified: boolean;
  createdAt: string;
  updatedAt: string;
  openedForBrokersAt: string | null;
  images: PropertyImage[];
}

/**
 * A property as its representing broker sees it (`PropertyBrokerResponse`):
 * with the address and the agreed price, never the seller or the expected price.
 */
export interface BrokerProperty extends Omit<PropertyDetails, 'expectedPrice'> {
  id: string;
  status: PropertyStatus;
  agreedPrice: number | null;
  /** True while Represented: the broker may change the listing and its photos. */
  canEdit: boolean;
  /** The badge "Cadastre checked": the broker checked the cadastre and the ownership is clear. */
  cadastreVerified: boolean;
  representedAt: string | null;
  updatedAt: string;
  images: PropertyImage[];
}

/** A property in a list (`PropertyCardResponse`). Public: no seller, address or expected price. */
export interface PropertyCard {
  id: string;
  status: PropertyStatus;
  title: string;
  type: PropertyType;
  city: string;
  municipality: string;
  areaM2: number;
  rooms: number | null;
  floor: number | null;
  totalFloors: number | null;
  price: number | null;
  coverImageUrl: string | null;
  imageCount: number;
  /** The badge "Cadastre checked": the broker checked the cadastre and the ownership is clear. */
  cadastreVerified: boolean;
}

/** One property as everyone sees it (`PublicPropertyResponse`). */
export interface PublicProperty {
  id: string;
  status: PropertyStatus;
  title: string;
  description: string;
  type: PropertyType;
  city: string;
  municipality: string;
  areaM2: number;
  rooms: number | null;
  floor: number | null;
  totalFloors: number | null;
  yearBuilt: number | null;
  heating: HeatingType | null;
  condition: PropertyCondition | null;
  isFurnished: boolean;
  hasElevator: boolean;
  hasTerrace: boolean;
  hasParking: boolean;
  isRegistered: boolean;
  price: number | null;
  /** The badge "Cadastre checked": the broker checked the cadastre and the ownership is clear. */
  cadastreVerified: boolean;
  brokerId: string | null;
  images: PropertyImage[];
  createdAt: string;
}

/** What the broker found in the cadastre (body of `PUT /properties/{id}/cadastre`). */
export interface CadastreCheckRequest {
  ownerName: string;
  /** Mortgages and other encumbrances; empty when there are none. */
  encumbrances: string;
  isRegisteredInCadastre: boolean;
  note: string;
  /** The broker compares the owner in the cadastre with the seller. */
  ownerMatchesSeller: boolean;
  /** Required when the owner is not the seller. */
  powerOfAttorneyNote: string | null;
}

/** The cadastre check as the seller and the representing broker see it (`PropertyCadastreCheckResponse`). Never public. */
export interface CadastreCheck extends CadastreCheckRequest {
  propertyId: string;
  /** Where to download the power of attorney; null while there is none. */
  powerOfAttorneyUrl: string | null;
  isVerified: boolean;
  checkedAt: string;
}

/** One page of a list (`PagedResponse<T>`). */
export interface Page<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

/** Filters of a list, sent as the query string (`PropertySearchRequest`). Empty values are left out. */
export interface PropertySearch {
  city?: string;
  municipality?: string;
  type?: PropertyType | '';
  minPrice?: number | null;
  maxPrice?: number | null;
  minAreaM2?: number | null;
  maxAreaM2?: number | null;
  minRooms?: number | null;
  maxRooms?: number | null;
  sort?: PropertySort;
  page?: number;
}
