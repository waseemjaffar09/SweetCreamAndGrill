import {Component,inject,signal} from '@angular/core';
import {FormBuilder,ReactiveFormsModule,Validators as V} from '@angular/forms';
import {ActivatedRoute,Router,RouterLink} from '@angular/router';
import {firstValueFrom} from 'rxjs';
import {AuthService} from '../../core/services/auth';
import {CartStore} from '../../core/services/cart';
import {safeReturn} from '../../core/guards/access';
import {LucideStore} from '@lucide/angular';
import {AuthField,authFailure} from './auth-field';
import {RestaurantContext} from '../../core/services/restaurant';
import {CONFIG} from '../../core/config';
@Component({imports:[ReactiveFormsModule,RouterLink,LucideStore,AuthField],styleUrl:'./auth-page.scss',templateUrl:'./customer-auth.html'})
export class CustomerAuth {
  readonly ctx=inject(RestaurantContext);readonly brand=inject(CONFIG).name;
  private auth=inject(AuthService);private cart=inject(CartStore);private router=inject(Router);private route=inject(ActivatedRoute);
  readonly back=safeReturn(this.route.snapshot.queryParamMap.get('returnUrl')||'/menu');readonly registration=this.route.snapshot.routeConfig?.path==='register';readonly busy=signal(false);readonly message=signal('');
  private fb=inject(FormBuilder).nonNullable;
  readonly form=this.fb.group({firstName:['',this.registration?[V.required,V.maxLength(200)]:[]],lastName:['',this.registration?[V.required,V.maxLength(200)]:[]],phoneNumber:['',V.maxLength(30)],email:['',[V.required,V.email,V.maxLength(254)]],password:['',[V.required,V.maxLength(128),V.minLength(this.registration?12:1)]],confirmPassword:['',this.registration?V.required:[]]});
  readonly fields=([{key:'firstName',label:'First name',type:'text',autocomplete:'given-name'},{key:'lastName',label:'Last name',type:'text',autocomplete:'family-name'},{key:'email',label:'Email address',type:'email',autocomplete:this.registration?'email':'username'},{key:'phoneNumber',label:'Telephone (optional)',type:'tel',autocomplete:'tel'},{key:'password',label:'Password',type:'password',autocomplete:this.registration?'new-password':'current-password'},{key:'confirmPassword',label:'Confirm password',type:'password',autocomplete:'new-password'}] as const).filter(f=>this.registration||f.key==='email'||f.key==='password');
  readonly rules=[{label:'12–128 characters',test:(s:string)=>s.length>=12&&s.length<=128},{label:'Uppercase',test:(s:string)=>/[A-Z]/.test(s)},{label:'Lowercase',test:(s:string)=>/[a-z]/.test(s)},{label:'Number',test:(s:string)=>/[0-9]/.test(s)},{label:'Symbol',test:(s:string)=>/[^A-Za-z0-9]/.test(s)}];
  constructor(){this.ctx.load();}
  async submit(){if(this.busy())return;this.message.set('');this.form.markAllAsTouched();if(this.form.invalid)return;const data=this.form.getRawValue();if(this.registration){if(data.password!==data.confirmPassword)return;if(!this.rules.every(r=>r.test(data.password))){this.message.set('Meet each password requirement before creating your account.');return;}}
    this.busy.set(true);try{const guest=!this.cart.owner()&&!!this.cart.count();if(this.registration)await firstValueFrom(this.auth.register(data));await this.auth.login(data.email,data.password);this.form.reset();if(guest&&!await this.cart.merge()){this.cart.error.set('Signed in, but basket merge was not confirmed. Review your basket before checkout.');await this.router.navigateByUrl('/cart');return;}await this.router.navigateByUrl(this.back);}catch(e){this.message.set(authFailure(e,this.registration));}finally{this.busy.set(false);}}
}
