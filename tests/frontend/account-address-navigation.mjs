import assert from 'node:assert/strict';
import {havenDeliveryReturnHref,havenDeliveryAddressHref,safeAddressReturnHref} from '../../apps/web/src/services/account-address-navigation.ts';
const id='a7609f56-7ddf-459f-80fc-6fc2c27175a7',back=havenDeliveryReturnHref(id);
assert.equal(back,`/dashboard/donations/contributions?sponsorshipId=${id}&deliveryConsent=1`);
assert.equal(safeAddressReturnHref(back),back);
for(const value of [null,'','https://example.com','//example.com','/\\example.com','/account/settings','/dashboard/donations/contributions?sponsorshipId=bad&deliveryConsent=1',`/dashboard/donations/contributions?sponsorshipId=${id}`])assert.equal(safeAddressReturnHref(value),null);
const settings=new URL(havenDeliveryAddressHref(id,true),'http://localhost:3000');
assert.equal(settings.pathname,'/account/settings');assert.equal(settings.hash,'#addresses');assert.equal(settings.searchParams.get('addressAction'),'add');assert.equal(settings.searchParams.get('returnTo'),back);assert.equal(havenDeliveryReturnHref('bad'),null);
console.log('PASS: valid sponsorship return, external/malformed return rejection, existing Settings destination and explicit add action');
