import { Routes } from '@angular/router';
import { adminPages } from './navigation';
import { accessGuard,operators } from '../../core/guards/access';
const catalogue=()=>import('./catalogue/pages').then(m=>m.CataloguePage);
const productEditor=()=>import('./catalogue/pages').then(m=>m.ProductEditorPage);
export const adminPageLoaders={
  dashboard:()=>import('./dashboard').then(m=>m.Dashboard), users:()=>import('./users').then(m=>m.Users),
  orders:()=>import('./operations/orders').then(m=>m.Orders), 'orders/history':()=>import('./operations/orders').then(m=>m.Orders),
  payments:()=>import('./operations/payments').then(m=>m.PaymentsPage), 'opening-hours':()=>import('./operations/hours').then(m=>m.HoursPage),
  'restaurant-settings':()=>import('./operations/settings').then(m=>m.SettingsPage), 'delivery-zones':()=>import('./operations/zones').then(m=>m.ZonesPage),
  menus:catalogue, categories:catalogue, products:catalogue, modifiers:catalogue, allergens:catalogue, promotions:catalogue
} satisfies Record<string,NonNullable<Routes[number]['loadComponent']>>;
export const adminRoutes:Routes=[{path:'',loadComponent:()=>import('../../layouts/admin').then(m=>m.AdminLayout),children:[
  {path:'',pathMatch:'full',redirectTo:'dashboard'},
  {path:'profile',title:'My Profile',data:{roles:operators},canActivate:[accessGuard],loadComponent:()=>import('./account').then(m=>m.ProfilePage)},
  {path:'password',title:'Change Password',data:{roles:operators},canActivate:[accessGuard],loadComponent:()=>import('./account').then(m=>m.PasswordPage)},
  {path:'products/new',title:'Create product',data:{roles:['Admin']},canActivate:[accessGuard],loadComponent:productEditor},
  {path:'products/:id/edit',title:'Edit product',data:{roles:['Admin']},canActivate:[accessGuard],loadComponent:productEditor},
  ...adminPages.map(p=>({path:p.path,title:p.title,data:{section:p.group,roles:p.staff?operators:['Admin']},canActivate:[accessGuard],...(p.path==='restaurant-settings'?{canDeactivate:[(page:import('./operations/settings').SettingsPage)=>page.canLeave()]}:{}),loadComponent:adminPageLoaders[p.path]})),
  {path:'orders/:id',title:'Order details',data:{roles:operators},canActivate:[accessGuard],loadComponent:()=>import('./operations/orders').then(m=>m.OrderDetail)}]}];
