import { InjectionToken } from '@angular/core';
export const CONFIG = new InjectionToken('Ordering configuration',{providedIn:'root',factory:()=>({api:'/api/v1',hub:'/hubs/orders',name:'Sweet Cream & Grill',currency:'GBP',canonicalOrigin:''})});
