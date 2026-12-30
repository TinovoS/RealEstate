import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { CadastreCheckComponent, checkDocument, toCadastreRequest } from './cadastre-check.component';
import { CadastreCheck } from './property.models';

const url = `${environment.apiUrl}/properties/p1/cadastre`;

const check: CadastreCheck = {
  propertyId: 'p1',
  ownerName: 'Jovan Petrović',
  encumbrances: '',
  isRegisteredInCadastre: true,
  note: '',
  ownerMatchesSeller: false,
  powerOfAttorneyNote: 'Vlasnik je otac prodavca.',
  powerOfAttorneyUrl: null,
  isVerified: false,
  checkedAt: '2026-12-28T10:00:00Z',
};

function create(editable: boolean) {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(CadastreCheckComponent);
  fixture.componentRef.setInput('propertyId', 'p1');
  fixture.componentRef.setInput('editable', editable);
  fixture.detectChanges();
  return { http, fixture, element: fixture.nativeElement as HTMLElement };
}

describe('CadastreCheckComponent', () => {
  it('accepts only PDF, JPEG or PNG up to 5 MB', () => {
    expect(checkDocument(new File(['x'], 'p.pdf', { type: 'application/pdf' }))).toBeNull();
    expect(checkDocument(new File(['x'], 'p.docx', { type: 'application/msword' }))).toContain('only PDF, JPEG or PNG');
    expect(checkDocument(new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'p.png', { type: 'image/png' }))).toContain('larger than 5 MB');
  });

  it('trims the text and drops the power of attorney note when the owner is the seller', () => {
    const request = toCadastreRequest({
      ownerName: ' Petar Petrović ',
      encumbrances: ' Hipoteka ',
      isRegisteredInCadastre: true,
      note: ' ',
      ownerMatchesSeller: true,
      powerOfAttorneyNote: 'stari tekst',
    });

    expect(request).toEqual({
      ownerName: 'Petar Petrović',
      encumbrances: 'Hipoteka',
      isRegisteredInCadastre: true,
      note: '',
      ownerMatchesSeller: true,
      powerOfAttorneyNote: null,
    });
  });

  it('lets the broker record the first check after a 404', () => {
    const { http, fixture, element } = create(true);
    http.expectOne(url).flush({ title: 'Not checked yet' }, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(element.querySelector('[role=alert]')).toBeNull();

    const owner = element.querySelector<HTMLInputElement>('input[formcontrolname=ownerName]')!;
    owner.value = 'Petar Petrović';
    owner.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne(url);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body.ownerName).toBe('Petar Petrović');
    expect(request.request.body.ownerMatchesSeller).toBe(true);
    request.flush({ ...check, ownerName: 'Petar Petrović', ownerMatchesSeller: true, powerOfAttorneyNote: null, isVerified: true });
    fixture.detectChanges();

    expect(element.textContent).toContain('Cadastre checked');
    http.verify();
  });

  it('asks for the power of attorney note when the owner is not the seller', () => {
    const { http, fixture, element } = create(true);
    http.expectOne(url).flush({}, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();

    const owner = element.querySelector<HTMLInputElement>('input[formcontrolname=ownerName]')!;
    owner.value = 'Jovan Petrović';
    owner.dispatchEvent(new Event('input'));
    element.querySelector<HTMLInputElement>('input[formcontrolname=ownerMatchesSeller]')!.click();
    fixture.detectChanges();
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(element.textContent).toContain('Write which power of attorney is needed.');
    http.expectNone(url);
  });

  it('shows the seller the check without a form, and that the power of attorney is missing', () => {
    const { http, fixture, element } = create(false);
    http.expectOne(url).flush(check);
    fixture.detectChanges();

    expect(element.querySelector('form')).toBeNull();
    expect(element.textContent).toContain('Jovan Petrović (not the seller)');
    expect(element.textContent).toContain('The power of attorney is missing');
    expect(element.querySelector('.verified')).toBeNull();
  });
});
