import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'home' },
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/login/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/register/register.page').then((m) => m.RegisterPage),
  },
  // Pages for signed-in users: the shell shows the top bar, the child page goes below it.
  // Add new pages here as children.
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./core/layout/shell.component').then((m) => m.ShellComponent),
    children: [
      {
        path: 'home',
        loadComponent: () => import('./features/home/home.page').then((m) => m.HomePage),
      },
      {
        path: 'profile',
        loadComponent: () => import('./features/profile/profile.page').then((m) => m.ProfilePage),
      },
      // Property: the list and detail for every signed-in user, the seller's own properties for sellers.
      {
        path: 'properties',
        loadComponent: () =>
          import('./features/properties/properties.page').then((m) => m.PropertiesPage),
      },
      {
        path: 'properties/:id',
        loadComponent: () =>
          import('./features/properties/property-detail.page').then((m) => m.PropertyDetailPage),
      },
      {
        path: 'my-properties',
        canActivate: [roleGuard('Seller')],
        loadComponent: () =>
          import('./features/properties/my-properties.page').then((m) => m.MyPropertiesPage),
      },
      {
        path: 'my-properties/new',
        canActivate: [roleGuard('Seller')],
        loadComponent: () =>
          import('./features/properties/property-form.page').then((m) => m.PropertyFormPage),
      },
      {
        path: 'my-properties/:id',
        canActivate: [roleGuard('Seller')],
        loadComponent: () =>
          import('./features/properties/property-form.page').then((m) => m.PropertyFormPage),
      },
      {
        path: 'auctions',
        loadComponent: () => import('./features/auctions/auctions.page').then((m) => m.AuctionsPage),
      },
      // Sales: the broker chooses a buyer, and both answer on the page of the sale.
      {
        path: 'my-listings/:id/buyers',
        canActivate: [roleGuard('Broker')],
        loadComponent: () =>
          import('./features/sales/auction-buyers.page').then((m) => m.AuctionBuyersPage),
      },
      {
        path: 'sales',
        canActivate: [roleGuard('Broker', 'Buyer')],
        loadComponent: () => import('./features/sales/sales.page').then((m) => m.SalesPage),
      },
      {
        path: 'sales/:id',
        canActivate: [roleGuard('Broker', 'Buyer')],
        loadComponent: () => import('./features/sales/sale.page').then((m) => m.SalePage),
      },
      // Brokerage: the seller's offers and choice, the broker's offers, contract and listings.
      {
        path: 'my-properties/:id/offers',
        canActivate: [roleGuard('Seller')],
        loadComponent: () =>
          import('./features/brokerage/property-offers.page').then((m) => m.PropertyOffersPage),
      },
      {
        path: 'my-offers',
        canActivate: [roleGuard('Broker')],
        loadComponent: () => import('./features/brokerage/my-offers.page').then((m) => m.MyOffersPage),
      },
      {
        path: 'my-listings',
        canActivate: [roleGuard('Broker')],
        loadComponent: () => import('./features/brokerage/my-listings.page').then((m) => m.MyListingsPage),
      },
      {
        path: 'my-listings/:id',
        canActivate: [roleGuard('Broker')],
        data: { mode: 'broker' },
        loadComponent: () =>
          import('./features/properties/property-form.page').then((m) => m.PropertyFormPage),
      },
      {
        path: 'contracts',
        canActivate: [roleGuard('Seller', 'Broker')],
        loadComponent: () => import('./features/brokerage/contracts.page').then((m) => m.ContractsPage),
      },
    ],
  },
  // Any other address: a "page not found" page, without a guard, so guests see it too.
  {
    path: '**',
    loadComponent: () =>
      import('./features/not-found/not-found.page').then((m) => m.NotFoundPage),
  },
];
