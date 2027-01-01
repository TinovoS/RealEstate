import { UserRole } from '../auth/auth.models';

/** One link in the top bar. Without `roles` every signed-in user sees it. */
export interface NavLink {
  path: string;
  label: string;
  roles?: readonly UserRole[];
}

/**
 * Links in the top bar, in display order. A page for some roles only gets `roles` here
 * and `canActivate: [roleGuard(...)]` with the same roles on its route in `app.routes.ts`.
 */
export const NAV_LINKS: readonly NavLink[] = [
  { path: '/home', label: 'Home' },
  { path: '/properties', label: 'Properties' },
  { path: '/auctions', label: 'Auctions' },
  { path: '/my-properties', label: 'My properties', roles: ['Seller'] },
  { path: '/my-offers', label: 'My offers', roles: ['Broker'] },
  { path: '/my-listings', label: 'My listings', roles: ['Broker'] },
  { path: '/contracts', label: 'Contracts', roles: ['Seller', 'Broker'] },
  { path: '/sales', label: 'Sales', roles: ['Broker', 'Buyer'] },
  { path: '/profile', label: 'Profile' },
];

/** The links a user with this role sees. */
export function linksForRole(links: readonly NavLink[], role: string | undefined): NavLink[] {
  return links.filter((link) => !link.roles || link.roles.some((allowed) => allowed === role));
}
