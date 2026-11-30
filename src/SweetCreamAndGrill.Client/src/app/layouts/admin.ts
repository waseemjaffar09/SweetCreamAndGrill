import {Component,computed,effect,inject,signal} from '@angular/core';
import {DatePipe} from '@angular/common';
import {BreakpointObserver} from '@angular/cdk/layout';
import {MatSidenavModule} from '@angular/material/sidenav';
import {Router,RouterLink,RouterLinkActive,RouterOutlet,NavigationEnd} from '@angular/router';
import {toSignal} from '@angular/core/rxjs-interop';
import {map,filter} from 'rxjs';
import {LucideBell,LucideStore,LucideLayoutGrid,LucideBookOpen,LucideLayers,LucideUtensils,LucideSlidersHorizontal,LucideWheat,LucideTags} from '@lucide/angular';
import {adminPages} from '../features/admin/navigation';
import {AuthState,AuthService} from '../core/services/auth';
import {RestaurantContext} from '../core/services/restaurant';
import {CONFIG} from '../core/config';
import {OperatorNotifications} from '../features/admin/portal-data';
import {MatMenuModule} from '@angular/material/menu';
import {AdminStatusIndicator} from '../features/admin/presentation';
import {LucideMenu,LucideTruck,LucideClock,LucideHistory,LucideClipboardList,LucideUsers,LucideCreditCard,LucideSettings,LucideChevronsUpDown} from '@lucide/angular';
@Component({imports:[RouterLink,RouterLinkActive,RouterOutlet,MatSidenavModule,MatMenuModule,AdminStatusIndicator,DatePipe,LucideMenu,LucideTruck,LucideClock,LucideHistory,LucideClipboardList,LucideUsers,LucideCreditCard,LucideSettings,LucideChevronsUpDown,LucideBell,LucideStore,LucideLayoutGrid,LucideBookOpen,LucideLayers,LucideUtensils,LucideSlidersHorizontal,LucideWheat,LucideTags],providers:[OperatorNotifications],templateUrl:'./admin.html',styleUrl:'../features/admin/portal.scss'})
export class AdminLayout {readonly auth=inject(AuthState);private service=inject(AuthService);readonly notices=inject(OperatorNotifications);readonly ctx=inject(RestaurantContext);readonly brand=inject(CONFIG).name;private router=inject(Router);readonly collapsed=signal(false);readonly panel=signal(false);readonly mobile=toSignal(inject(BreakpointObserver).observe('(max-width:959px)').pipe(map(s=>s.matches)),{initialValue:true});readonly compact=computed(()=>!this.mobile()&&this.collapsed());readonly groups=[...new Set(adminPages.map(p=>p.group))];groupPages(group:string){return adminPages.filter(p=>p.group===group&&(p.staff||this.auth.isAdmin()));}private url=toSignal(this.router.events.pipe(filter(e=>e instanceof NavigationEnd),map(e=>e.urlAfterRedirects)),{initialValue:this.router.url});readonly pageTitle=computed(()=>adminPages.find(p=>'/admin/'+p.path===this.url())?.title||'Account');constructor(){this.ctx.load();effect(()=>{if(!this.auth.canAccessAdmin()){this.notices.clear();void this.notices.hub.stop();void this.router.navigateByUrl('/admin/login');}else if(!this.auth.isAdmin()&&adminPages.some(p=>!p.staff&&'/admin/'+p.path===this.url()))void this.router.navigateByUrl('/access-denied');});}async logout(){try{await this.service.logout();}catch{/* local state is cleared by AuthService */}await this.router.navigateByUrl('/admin/login');}}
