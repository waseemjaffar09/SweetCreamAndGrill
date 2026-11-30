import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

// Strip provider return parameters before router initialization. Authority comes from the order API.
if (typeof window !== 'undefined' && /^\/orders\/[\da-f-]+\/?$/i.test(location.pathname) && location.search) {
  history.replaceState(history.state, '', location.pathname);
}
bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
