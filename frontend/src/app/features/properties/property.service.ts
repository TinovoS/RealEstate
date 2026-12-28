import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  BrokerProperty,
  CadastreCheck,
  CadastreCheckRequest,
  Page,
  PropertyCard,
  PropertyDetails,
  PropertyImage,
  PropertySearch,
  PublicProperty,
  SellerProperty,
} from './property.models';

/** Calls to the Property service through the gateway. The interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class PropertyService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/properties`;

  /** `GET /properties`: the public list (Represented, Listed, Sold), 20 per page. */
  search(search: PropertySearch): Observable<Page<PropertyCard>> {
    return this.http.get<Page<PropertyCard>>(this.base, { params: toParams(search) });
  }

  /** `GET /properties/open-for-brokers`: properties open for offers (brokers only). */
  searchOpenForBrokers(search: PropertySearch): Observable<Page<PropertyCard>> {
    return this.http.get<Page<PropertyCard>>(`${this.base}/open-for-brokers`, { params: toParams(search) });
  }

  /** `GET /properties/{id}`: one property, if this user may see it. */
  get(id: string): Observable<PublicProperty> {
    return this.http.get<PublicProperty>(`${this.base}/${id}`);
  }

  /** `GET /properties/mine`: the seller's properties, newest first. */
  listMine(): Observable<SellerProperty[]> {
    return this.http.get<SellerProperty[]>(`${this.base}/mine`);
  }

  /** `GET /properties/mine/{id}`: one of the seller's properties, with the private fields. */
  getMine(id: string): Observable<SellerProperty> {
    return this.http.get<SellerProperty>(`${this.base}/mine/${id}`);
  }

  /** `POST /properties`: a new property in Draft. */
  create(details: PropertyDetails): Observable<SellerProperty> {
    return this.http.post<SellerProperty>(this.base, details);
  }

  /** `PUT /properties/{id}`: new details, only while Draft. */
  update(id: string, details: PropertyDetails): Observable<SellerProperty> {
    return this.http.put<SellerProperty>(`${this.base}/${id}`, details);
  }

  /** `DELETE /properties/{id}`: only while Draft. */
  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}`);
  }

  /** `POST /properties/{id}/open-for-brokers`: Draft → OpenForBrokers. */
  openForBrokers(id: string): Observable<SellerProperty> {
    return this.http.post<SellerProperty>(`${this.base}/${id}/open-for-brokers`, null);
  }

  /** `GET /properties/represented` (Broker): the properties I represent, newest contract first. */
  listRepresented(): Observable<BrokerProperty[]> {
    return this.http.get<BrokerProperty[]>(`${this.base}/represented`);
  }

  /** `GET /properties/represented/{id}` (Broker): one property I represent. */
  getRepresented(id: string): Observable<BrokerProperty> {
    return this.http.get<BrokerProperty>(`${this.base}/represented/${id}`);
  }

  /** `PUT /properties/{id}/listing` (Broker): new details while Represented; the seller's expected price stays. */
  updateListing(id: string, details: PropertyDetails): Observable<BrokerProperty> {
    return this.http.put<BrokerProperty>(`${this.base}/${id}/listing`, details);
  }

  /** `POST /properties/{id}/images`: one JPEG or PNG, at most 5 MB (the seller while Draft, the broker while Represented). */
  uploadImage(id: string, file: File): Observable<PropertyImage> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<PropertyImage>(`${this.base}/${id}/images`, form);
  }

  /** `DELETE /properties/{id}/images/{imageId}`. */
  deleteImage(id: string, imageId: string): Observable<void> {
    return this.http.delete<void>(`${this.base}/${id}/images/${imageId}`);
  }

  /** `POST /properties/{id}/images/{imageId}/cover`: returns the gallery. */
  setCover(id: string, imageId: string): Observable<PropertyImage[]> {
    return this.http.post<PropertyImage[]>(`${this.base}/${id}/images/${imageId}/cover`, null);
  }

  /** `PUT /properties/{id}/images/order`: returns the gallery. */
  reorderImages(id: string, imageIds: string[]): Observable<PropertyImage[]> {
    return this.http.put<PropertyImage[]>(`${this.base}/${id}/images/order`, { imageIds });
  }

  /** `GET /properties/{id}/cadastre`: for the seller and the representing broker; 404 until the broker checks. */
  getCadastreCheck(id: string): Observable<CadastreCheck> {
    return this.http.get<CadastreCheck>(`${this.base}/${id}/cadastre`);
  }

  /** `PUT /properties/{id}/cadastre`: the representing broker records or corrects the check. */
  recordCadastreCheck(id: string, check: CadastreCheckRequest): Observable<CadastreCheck> {
    return this.http.put<CadastreCheck>(`${this.base}/${id}/cadastre`, check);
  }

  /** `PUT /properties/{id}/cadastre/power-of-attorney`: one PDF, JPEG or PNG file of at most 5 MB. */
  uploadPowerOfAttorney(id: string, file: File): Observable<CadastreCheck> {
    const form = new FormData();
    form.append('file', file);
    return this.http.put<CadastreCheck>(`${this.base}/${id}/cadastre/power-of-attorney`, form);
  }

  /**
   * An image file as a Blob. Images of a draft need the token, which an `<img src>` cannot send,
   * so the app loads every image through HttpClient (the interceptor adds the token).
   */
  loadImage(url: string): Observable<Blob> {
    return this.http.get(`${environment.apiUrl}${url}`, { responseType: 'blob' });
  }
}

/** The filters as a query string, without empty values. */
export function toParams(search: PropertySearch): HttpParams {
  let params = new HttpParams();
  for (const [key, value] of Object.entries(search)) {
    if (value !== undefined && value !== null && value !== '') {
      params = params.set(key, String(value));
    }
  }
  return params;
}
