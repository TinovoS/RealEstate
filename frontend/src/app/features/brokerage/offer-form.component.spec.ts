import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { environment } from '../../../environments/environment';
import { OfferFormComponent, dateInDays, describeFormProblems, describeOfferError } from './offer-form.component';

describe('OfferFormComponent', () => {
  it('makes dates for the date input', () => {
    expect(dateInDays(30, new Date('2026-12-25T12:00:00Z'))).toBe('2027-01-24');
  });

  it('says what is missing before sending', () => {
    expect(describeFormProblems({ amount: null, validUntil: '', message: 'kratko' })).toEqual([
      'Enter the amount.',
      'Choose until when the offer is valid.',
      'Write the seller a message of at least 10 characters.',
    ]);
    expect(describeFormProblems({ amount: 150000, validUntil: '2027-01-24', message: 'Dobra poruka za prodavca.' })).toEqual([]);
  });

  it('explains the answers of the service', () => {
    const conflict = new HttpErrorResponse({ status: 409, error: { detail: 'You already have an active offer for this property.' } });
    const gone = new HttpErrorResponse({ status: 404 });

    expect(describeOfferError(conflict)).toEqual(['You already have an active offer for this property.']);
    expect(describeOfferError(gone)).toEqual(['This property is no longer open for offers.']);
  });

  it('sends the offer with the end of the chosen day and shows that it was sent', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])] });
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(OfferFormComponent);
    fixture.componentRef.setInput('propertyId', 'p1');
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    const amount = element.querySelector<HTMLInputElement>('input[type=number]')!;
    amount.value = '185000';
    amount.dispatchEvent(new Event('input'));
    const message = element.querySelector('textarea')!;
    message.value = '  Prodao sam tri slična stana ove godine.  ';
    message.dispatchEvent(new Event('input'));
    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne(`${environment.apiUrl}/broker-offers`);
    expect(request.request.body.propertyId).toBe('p1');
    expect(request.request.body.amount).toBe(185000);
    expect(request.request.body.message).toBe('Prodao sam tri slična stana ove godine.');
    expect(new Date(request.request.body.validUntil).getHours()).toBe(23);
    request.flush({ id: 'o1' });
    fixture.detectChanges();

    expect(element.textContent).toContain('Offer sent.');
    http.verify();
  });
});
