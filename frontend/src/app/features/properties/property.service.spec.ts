import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { PropertyService, toParams } from './property.service';

describe('PropertyService', () => {
  let service: PropertyService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(PropertyService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('leaves empty filters out of the query string', () => {
    const params = toParams({ city: 'Beograd', municipality: '', type: '', minPrice: null, maxRooms: undefined, page: 2 });

    expect(params.toString()).toBe('city=Beograd&page=2');
  });

  it('searches the public list through the gateway', () => {
    service.search({ city: 'Beograd', sort: 'PriceLowToHigh' }).subscribe();

    const request = http.expectOne(`${environment.apiUrl}/properties?city=Beograd&sort=PriceLowToHigh`);
    expect(request.request.method).toBe('GET');
    request.flush({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 });
  });

  it('uploads an image as multipart form data with the field "file"', () => {
    const file = new File([new Uint8Array([0xff, 0xd8, 0xff])], 'stan.jpg', { type: 'image/jpeg' });

    service.uploadImage('p1', file).subscribe();

    const request = http.expectOne(`${environment.apiUrl}/properties/p1/images`);
    expect(request.request.method).toBe('POST');
    expect((request.request.body as FormData).get('file')).toBeInstanceOf(File);
    request.flush({});
  });

  it('loads an image as a blob from the API base', () => {
    service.loadImage('/properties/p1/images/i1').subscribe();

    const request = http.expectOne(`${environment.apiUrl}/properties/p1/images/i1`);
    expect(request.request.responseType).toBe('blob');
    request.flush(new Blob());
  });
});
