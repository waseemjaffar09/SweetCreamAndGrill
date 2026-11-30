import { inject } from '@angular/core';
import { CanActivateFn,Router } from '@angular/router';
import { AuthService,AuthState } from '../services/auth';
import { Role } from '../models/contracts';
export const operators:Role[]=['Admin','Staff'];
export const accessGuard:CanActivateFn=async(route,state)=>{
  const auth=inject(AuthService),session=inject(AuthState),router=inject(Router);
  await auth.initialize();
  if(!session.isAuthenticated())return router.createUrlTree([/^\/admin(?:\/|$)/.test(state.url)?'/admin/login':'/auth/login'],{queryParams:{returnUrl:safeReturn(state.url)}});
  const roles=route.data['roles'] as Role[]|undefined;
  return !roles || roles.some(r=>session.roles().includes(r)) || router.parseUrl('/access-denied');
};
export function safeReturn(url:string){return /^\/(?:menu|account|cart|orders|checkout|admin)(?:\/[a-z\d-]+)*\/?$/i.test(url)?url:'/menu'}
