import { NAV_LINKS, NavLink, linksForRole } from './nav-links';

const links: NavLink[] = [
  { path: '/home', label: 'Home' },
  { path: '/my-properties', label: 'My properties', roles: ['Seller', 'Broker'] },
  { path: '/search', label: 'Search', roles: ['Buyer', 'Broker'] },
];

const labels = (role: string | undefined) => linksForRole(links, role).map((link) => link.label);

describe('linksForRole', () => {
  it('shows a seller the shared links and the seller links', () => {
    expect(labels('Seller')).toEqual(['Home', 'My properties']);
  });

  it('shows a buyer the shared links and the buyer links', () => {
    expect(labels('Buyer')).toEqual(['Home', 'Search']);
  });

  it('shows a broker both', () => {
    expect(labels('Broker')).toEqual(['Home', 'My properties', 'Search']);
  });

  it('shows only the shared links when the role is unknown', () => {
    expect(labels(undefined)).toEqual(['Home']);
    expect(labels('Admin')).toEqual(['Home']);
  });

  it('gives sellers and brokers their brokerage pages in the real menu', () => {
    const real = (role: string) => linksForRole(NAV_LINKS, role).map((link) => link.label);

    expect(real('Seller')).toEqual(['Home', 'Properties', 'Auctions', 'My properties', 'Contracts', 'Profile']);
    expect(real('Broker')).toEqual(['Home', 'Properties', 'Auctions', 'My offers', 'My listings', 'Contracts', 'Sales', 'Profile']);
    expect(real('Buyer')).toEqual(['Home', 'Properties', 'Auctions', 'Sales', 'Profile']);
  });
});
