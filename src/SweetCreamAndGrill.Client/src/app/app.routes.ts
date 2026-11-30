import { isDevMode } from '@angular/core';
import { Routes } from '@angular/router';
import { accessGuard,operators } from './core/guards/access';

const page=()=>import('./shared/components/route-page').then(m=>m.RoutePage);
const customerAuth=()=>import('./features/auth/customer-auth').then(m=>m.CustomerAuth);
export const routes:Routes=[
  {path:'',pathMatch:'full',redirectTo:'menu'},
  {path:'admin/login',title:'Administration sign in',data:{private:true},loadComponent:()=>import('./features/admin/login').then(m=>m.AdminLogin)},
  {path:'admin',data:{roles:operators,private:true,layout:'admin'},canActivate:[accessGuard],loadChildren:()=>import('./features/admin/routes').then(m=>m.adminRoutes)},
  {path:'auth',data:{private:true,layout:'auth'},children:[{path:'login',title:'Sign in',loadComponent:customerAuth},{path:'register',title:'Create an account',loadComponent:customerAuth}]},
  ...(isDevMode()?[{path:'dev/design-system',title:'Design system',data:{private:true},loadComponent:()=>import('./features/design-preview').then(m=>m.DesignPreview)}]:[]),
  {path:'',loadComponent:()=>import('./layouts/customer').then(m=>m.CustomerLayout),data:{layout:'customer'},children:[
    {path:'menu',title:'Menu',data:{description:'Browse the Sweet Cream & Grill ordering menu.'},loadComponent:()=>import('./features/customer/menu-shell').then(m=>m.MenuShell)},
    {path:'cart',title:'Basket',data:{private:true},loadComponent:()=>import('./features/customer/cart/basket-page').then(m=>m.BasketPage)},
    {path:'checkout',title:'Checkout',data:{private:true},loadComponent:()=>import('./features/customer/checkout/checkout-page').then(m=>m.CheckoutPage)},
    {path:'orders/:id',title:'Order status',data:{private:true},loadComponent:()=>import('./features/customer/checkout/order-page').then(m=>m.OrderPage)},
    {path:'account/orders',title:'My orders',data:{private:true},canActivate:[accessGuard],loadComponent:()=>import('./features/customer/orders/order-history').then(m=>m.OrderHistory)},
    {path:'account',title:'Account',data:{private:true},canActivate:[accessGuard],loadComponent:()=>import('./features/customer/orders/order-history').then(m=>m.AccountPage)},
    {path:'access-denied',title:'Access denied',data:{private:true,message:'Your account does not have access to this page.'},loadComponent:page},
    {path:'**',title:'Page not found',data:{private:true,message:'This page could not be found.'},loadComponent:page}]}];
