// Phone build (ng build --configuration lan): Bank.Api 'lan' profile on this computer's local IP.
// Update the IP when the network changes, and regenerate the certificate (docs/setup.md, section 6).
export const environment = {
  apiUrl: 'https://192.168.90.126:7443',
};
