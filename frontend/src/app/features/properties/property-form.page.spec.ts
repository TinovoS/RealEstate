import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { MAX_IMAGES, PropertyFormPage, checkFiles, describeSaveError, fieldsFor, toDetails } from './property-form.page';

const base = {
  title: '  Plac na Fruškoj gori ',
  description: 'Građevinski plac sa pogledom.',
  type: 'Land' as const,
  city: 'Sremski Karlovci',
  municipality: 'Sremski Karlovci',
  address: 'Stražilovska bb',
  areaM2: 1200,
  rooms: 3,
  floor: 2,
  totalFloors: 2,
  yearBuilt: 1990,
  heating: 'Electric' as const,
  condition: 'Good' as const,
  isFurnished: false,
  hasElevator: false,
  hasTerrace: false,
  hasParking: false,
  isRegistered: true,
  expectedPrice: 45000,
};

const file = (name: string, type: string, size = 100) => new File([new Uint8Array(size)], name, { type });

describe('property form', () => {
  it('shows the fields each type has, like the service rules', () => {
    expect(fieldsFor('Apartment')).toEqual({ rooms: true, floor: true, totalFloors: true, building: true });
    expect(fieldsFor('House')).toEqual({ rooms: true, floor: false, totalFloors: true, building: true });
    expect(fieldsFor('Land')).toEqual({ rooms: false, floor: false, totalFloors: false, building: false });
  });

  it('sends the fields land does not have as empty, and trims the text', () => {
    const details = toDetails(base);

    expect(details.rooms).toBeNull();
    expect(details.floor).toBeNull();
    expect(details.totalFloors).toBeNull();
    expect(details.yearBuilt).toBeNull();
    expect(details.heating).toBeNull();
    expect(details.condition).toBeNull();
    expect(details.title).toBe('Plac na Fruškoj gori');
  });

  it('keeps the building fields for an apartment', () => {
    const details = toDetails({ ...base, type: 'Apartment' });

    expect(details.rooms).toBe(3);
    expect(details.floor).toBe(2);
    expect(details.heating).toBe('Electric');
  });

  it('accepts JPEG and PNG up to 5 MB, and no more than the free places', () => {
    const jpg = file('a.jpg', 'image/jpeg');
    const png = file('b.png', 'image/png');
    const pdf = file('c.pdf', 'application/pdf');
    const big = file('d.jpg', 'image/jpeg', 5 * 1024 * 1024 + 1);

    const problems = checkFiles([jpg, png, pdf, big], MAX_IMAGES - 1);

    expect(problems.has(jpg)).toBe(false);
    expect(problems.get(png)).toContain('at most 10');
    expect(problems.get(pdf)).toContain('only JPEG and PNG');
    expect(problems.get(big)).toContain('larger than 5 MB');
  });

  it('lists the field errors of a 400 and explains a 409', () => {
    const invalid = new HttpErrorResponse({
      status: 400,
      error: { errors: { Title: ['Title is required.'], Rooms: ['Land has no rooms.'] } },
    });
    const conflict = new HttpErrorResponse({
      status: 409,
      error: { title: 'Not allowed in the current status.', detail: 'Cannot change the details while the property is OpenForBrokers.' },
    });

    expect(describeSaveError(invalid)).toEqual(['Title is required.', 'Land has no rooms.']);
    expect(describeSaveError(conflict)).toEqual(['Cannot change the details while the property is OpenForBrokers.']);
  });
});

describe('property form for the broker', () => {
  it('loads the represented property, has no expected price and saves through the listing', () => {

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: ActivatedRoute, useValue: { snapshot: { paramMap: convertToParamMap({ id: 'p1' }), data: { mode: 'broker' } } } },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PropertyFormPage);
    const { expectedPrice: _hidden, ...listing } = { ...base, type: 'House' as const, floor: null };
    http.expectOne(`${environment.apiUrl}/properties/represented/p1`).flush({
      ...listing,
      id: 'p1',
      status: 'Represented',
      agreedPrice: 175000,
      canEdit: true,
      representedAt: '2026-12-25T10:00:00Z',
      updatedAt: '2026-12-25T10:00:00Z',
      images: [],
      cadastreVerified: false,
    });
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    // A represented property has the cadastre check under the photos; the broker has not checked yet.
    http.expectOne(`${environment.apiUrl}/properties/p1/cadastre`).flush({}, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(element.textContent).toContain('Cadastre check');

    expect(element.querySelector('input[formControlName=expectedPrice]')).toBeNull();
    expect(element.textContent).toContain('Agreed price');

    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const save = http.expectOne(`${environment.apiUrl}/properties/p1/listing`);
    expect(save.request.method).toBe('PUT');
    expect(save.request.body.expectedPrice).toBeNull();
    save.flush({});
    http.verify();
  });
});
