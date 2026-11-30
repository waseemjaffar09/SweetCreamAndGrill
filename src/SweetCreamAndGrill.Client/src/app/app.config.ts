import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter,TitleStrategy } from '@angular/router';
import { provideHttpClient,withInterceptors } from '@angular/common/http';
import { apiInterceptor } from './core/interceptors/api';
import { PageTitles } from './core/services/seo';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes), provideHttpClient(withInterceptors([apiInterceptor])), {provide:TitleStrategy,useClass:PageTitles}
  ]
};
